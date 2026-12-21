using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.Services;
using Organization_Tracker_System.Tests.Helpers;

namespace Organization_Tracker_System.Tests.Services;

// Sample data: E001 is Done, E002 is Open (30 participant slots, 10 volunteer slots).
// E002 already has U001 (participant) and U003 (volunteer). U002 and G001 have not joined E002.
[TestFixture]
public class EventRegistrationServiceTests
{
    private TestDb testDb = null!;

    [SetUp]
    public void SetUp()
    {
        testDb = new TestDb();   // fresh sample data before every test
    }

    private EventRegistrationService CreateService() => new(testDb.NewContext());

    private RegistrationModel? FindRegistration(string eventId, string userId)
    {
        using var db = testDb.NewContext();
        return db.Registration.FirstOrDefault(r => r.eventID == eventId && r.userID == userId);
    }

    private void SetSlots(string eventId, int participants, int volunteers)
    {
        using var db = testDb.NewContext();
        var ev = db.Events.Find(eventId)!;
        ev.participantSlots = participants;
        ev.volunteerSlots = volunteers;
        db.SaveChanges();
    }

    // ---------- reading ----------

    [Test]
    public void GetEventsWithRegistrations_ReturnsEveryEventWithItsRegistrations()
    {
        // Arrange
        var service = CreateService();

        // Act
        var events = service.GetEventsWithRegistrations();

        // Assert
        Assert.That(events, Has.Count.EqualTo(2));
        Assert.That(events.Single(e => e.eventID == "E001").registrations, Has.Count.EqualTo(4));
        Assert.That(events.Single(e => e.eventID == "E002").registrations, Has.Count.EqualTo(2));
    }

    [Test]
    public void GetHostsByEventId_GroupsHostNamesByEvent()
    {
        // Arrange
        var service = CreateService();

        // Act
        var hosts = service.GetHostsByEventId();

        // Assert
        Assert.That(hosts["E001"], Does.Contain("Paolo Mendoza"));
        Assert.That(hosts.ContainsKey("E002"), Is.True);
    }

    [Test]
    public void GetEvent_IncludesHostsAndRegistrations()
    {
        // Arrange
        var service = CreateService();

        // Act
        var ev = service.GetEvent("E001");

        // Assert
        Assert.That(ev, Is.Not.Null);
        Assert.That(ev!.hosts, Is.Not.Empty);
        Assert.That(ev.registrations, Has.Count.EqualTo(4));
    }

    [Test]
    public void GetEvent_ReturnsNullForUnknownId()
    {
        // Arrange
        var service = CreateService();

        // Act
        var ev = service.GetEvent("E999");

        // Assert
        Assert.That(ev, Is.Null);
    }

    // ---------- joining ----------

    [TestCase(JoinType.Participant)]
    [TestCase(JoinType.Volunteer)]
    public void Join_MemberCanJoinOpenEvent(JoinType joinAs)
    {
        // Arrange: Carlo (U002) has not joined E002
        var service = CreateService();

        // Act
        var result = service.Join("E002", "U002", joinAs, isGuest: false);

        // Assert
        Assert.That(result.Succeeded, Is.True);
        Assert.That(result.Message, Is.EqualTo($"You joined as a {joinAs}."));
        Assert.That(FindRegistration("E002", "U002")!.joinType, Is.EqualTo(joinAs));
    }

    [Test]
    public void Join_GuestIsAlwaysSavedAsParticipant()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.Join("E002", "G001", JoinType.Volunteer, isGuest: true);

        // Assert
        Assert.That(result.Succeeded, Is.True);
        Assert.That(FindRegistration("E002", "G001")!.joinType, Is.EqualTo(JoinType.Participant));
    }

    [Test]
    public void Join_UnknownEventIsNotFound()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.Join("E999", "U002", JoinType.Participant, isGuest: false);

        // Assert
        Assert.That(result.Status, Is.EqualTo(ResultStatus.NotFound));
    }

    [TestCase(EventStatus.Closed)]
    [TestCase(EventStatus.Done)]
    public void Join_RejectedWhenRegistrationIsNotOpen(EventStatus status)
    {
        // Arrange
        using (var db = testDb.NewContext())
        {
            db.Events.Find("E002")!.eventStatus = status;
            db.SaveChanges();
        }

        // Act
        var result = CreateService().Join("E002", "U002", JoinType.Participant, isGuest: false);

        // Assert
        Assert.That(result.Status, Is.EqualTo(ResultStatus.Invalid));
        Assert.That(result.Message, Is.EqualTo("Registration for this event is not open."));
        Assert.That(FindRegistration("E002", "U002"), Is.Null);
    }

    [Test]
    public void Join_RejectedWhenParticipantSlotsAreFull()
    {
        // Arrange: U001 already took the only participant slot
        SetSlots("E002", participants: 1, volunteers: 10);

        // Act
        var result = CreateService().Join("E002", "U002", JoinType.Participant, isGuest: false);

        // Assert
        Assert.That(result.Message, Is.EqualTo("No Participant slots left for this event."));
        Assert.That(FindRegistration("E002", "U002"), Is.Null);
    }

    [Test]
    public void Join_RejectedWhenVolunteerSlotsAreFull()
    {
        // Arrange: U003 already took the only volunteer slot
        SetSlots("E002", participants: 30, volunteers: 1);

        // Act
        var result = CreateService().Join("E002", "U002", JoinType.Volunteer, isGuest: false);

        // Assert
        Assert.That(result.Message, Is.EqualTo("No Volunteer slots left for this event."));
        Assert.That(FindRegistration("E002", "U002"), Is.Null);
    }

    [Test]
    public void Join_FullVolunteerSlotsDoNotBlockParticipants()
    {
        // Arrange
        SetSlots("E002", participants: 30, volunteers: 1);

        // Act
        var result = CreateService().Join("E002", "U002", JoinType.Participant, isGuest: false);

        // Assert
        Assert.That(result.Succeeded, Is.True);
    }

    [Test]
    public void Join_GuestIsBlockedByFullParticipantSlotsEvenWhenAskingToVolunteer()
    {
        // Arrange
        SetSlots("E002", participants: 1, volunteers: 10);

        // Act
        var result = CreateService().Join("E002", "G001", JoinType.Volunteer, isGuest: true);

        // Assert
        Assert.That(result.Message, Is.EqualTo("No Participant slots left for this event."));
    }

    [Test]
    public void Join_LastSlotCanBeTaken()
    {
        // Arrange: 1 taken, 1 left
        SetSlots("E002", participants: 2, volunteers: 10);

        // Act
        var result = CreateService().Join("E002", "U002", JoinType.Participant, isGuest: false);

        // Assert
        Assert.That(result.Succeeded, Is.True);
    }

    [TestCase("U001", JoinType.Participant)]
    [TestCase("U001", JoinType.Volunteer)]   // already joined as a participant, cannot also volunteer
    [TestCase("U003", JoinType.Participant)]
    public void Join_RejectedWhenAlreadyRegistered(string userId, JoinType joinAs)
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.Join("E002", userId, joinAs, isGuest: false);

        // Assert
        Assert.That(result.Message, Is.EqualTo("You have already registered for this event."));
        using var db = testDb.NewContext();
        Assert.That(db.Registration.Count(r => r.eventID == "E002" && r.userID == userId), Is.EqualTo(1));
    }

    // ---------- guests ----------

    [Test]
    public void FindOrCreateGuest_CreatesNewGuestWithNextId()
    {
        // Arrange: the only guest in the sample data is G001
        var service = CreateService();

        // Act
        var result = service.FindOrCreateGuest("  Juan Dela Cruz ", " juan@email.com ");

        // Assert
        Assert.That(result.Succeeded, Is.True);
        Assert.That(result.Guest!.userID, Is.EqualTo("G002"));

        using var db = testDb.NewContext();
        var saved = db.Users.Find("G002")!;
        Assert.That(saved.fullName, Is.EqualTo("Juan Dela Cruz"));
        Assert.That(saved.emailAddress, Is.EqualTo("juan@email.com"));
        Assert.That(saved.accountRole, Is.EqualTo(AccountRoles.Guest));
    }

    [Test]
    public void FindOrCreateGuest_ReusesExistingGuestProfile()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.FindOrCreateGuest("Liza R.", "liza.ramos@email.com");

        // Assert
        Assert.That(result.Succeeded, Is.True);
        Assert.That(result.Guest!.userID, Is.EqualTo("G001"));

        using var db = testDb.NewContext();
        Assert.That(db.Users.Count(), Is.EqualTo(6));   // nobody new was added
    }

    [TestCase("maria.santos@email.com")]   // member
    [TestCase("paolo.mendoza@email.com")]  // officer
    [TestCase("rafael.garcia@email.com")]  // developer
    public void FindOrCreateGuest_RejectsEmailOfRegisteredAccount(string email)
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.FindOrCreateGuest("Someone", email);

        // Assert
        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Message, Is.EqualTo("This email belongs to a registered account. Please log in instead."));
        Assert.That(result.Guest, Is.Null);
    }

    [TestCase("", "juan@email.com")]
    [TestCase("   ", "juan@email.com")]
    [TestCase(null, "juan@email.com")]
    [TestCase("Juan", "")]
    [TestCase("Juan", null)]
    public void FindOrCreateGuest_RejectsMissingNameOrEmail(string? fullName, string? email)
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.FindOrCreateGuest(fullName, email);

        // Assert
        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Message, Is.EqualTo("Please enter your full name and email (up to 100 characters each)."));
    }

    [Test]
    public void FindOrCreateGuest_RejectsTooLongNameOrEmail()
    {
        // Arrange
        var longText = new string('a', 101);

        // Act
        var longName = CreateService().FindOrCreateGuest(longText, "juan@email.com");
        var longEmail = CreateService().FindOrCreateGuest("Juan", longText + "@email.com");
        var exactly100 = CreateService().FindOrCreateGuest(new string('a', 100), "juan@email.com");

        // Assert
        Assert.That(longName.Succeeded, Is.False);
        Assert.That(longEmail.Succeeded, Is.False);
        Assert.That(exactly100.Succeeded, Is.True);
    }

    [Test]
    public void NewGuest_CanThenJoinAnEvent()
    {
        // Arrange
        var guest = CreateService().FindOrCreateGuest("Juan Dela Cruz", "juan@email.com").Guest!;

        // Act
        var result = CreateService().Join("E002", guest.userID, JoinType.Participant, isGuest: true);

        // Assert
        Assert.That(result.Succeeded, Is.True);
        Assert.That(FindRegistration("E002", "G002"), Is.Not.Null);
    }

    [TestCase(new string[0], "G001")]
    [TestCase(new[] { "U001", "U020" }, "G001")]           // member IDs are ignored
    [TestCase(new[] { "G001" }, "G002")]
    [TestCase(new[] { "G001", "G009", "G003" }, "G010")]   // highest + 1, not count + 1
    [TestCase(new[] { "G001", "Gabc", "X999" }, "G002")]   // odd IDs are skipped
    public void NextGuestId_IsHighestGuestNumberPlusOne(string[] existing, string expected)
    {
        // Arrange: the existing IDs come from the test case

        // Act
        var next = EventRegistrationService.NextGuestId(existing);

        // Assert
        Assert.That(next, Is.EqualTo(expected));
    }
}

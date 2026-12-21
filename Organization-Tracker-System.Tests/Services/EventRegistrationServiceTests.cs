using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.Services;
using Organization_Tracker_System.Tests.Helpers;

namespace Organization_Tracker_System.Tests.Services;

// Sample data: E001 is Done, E002 is Open (30 participant slots, 10 volunteer slots).
// E002 already has U001 (participant) and U003 (volunteer). U002 and G001 have not joined E002.
public class EventRegistrationServiceTests
{
    private readonly TestDb testDb = new();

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

    [Fact]
    public void GetEventsWithRegistrations_ReturnsEveryEventWithItsRegistrations()
    {
        var events = CreateService().GetEventsWithRegistrations();

        Assert.Equal(2, events.Count);
        Assert.Equal(4, events.Single(e => e.eventID == "E001").registrations.Count);
        Assert.Equal(2, events.Single(e => e.eventID == "E002").registrations.Count);
    }

    [Fact]
    public void GetHostsByEventId_GroupsHostNamesByEvent()
    {
        var hosts = CreateService().GetHostsByEventId();

        Assert.Contains("Paolo Mendoza", hosts["E001"]);
        Assert.True(hosts.ContainsKey("E002"));
    }

    [Fact]
    public void GetEvent_IncludesHostsAndRegistrations()
    {
        var ev = CreateService().GetEvent("E001");

        Assert.NotNull(ev);
        Assert.NotEmpty(ev.hosts);
        Assert.Equal(4, ev.registrations.Count);
    }

    [Fact]
    public void GetEvent_ReturnsNullForUnknownId()
    {
        Assert.Null(CreateService().GetEvent("E999"));
    }

    // ---------- joining ----------

    [Theory]
    [InlineData(JoinType.Participant)]
    [InlineData(JoinType.Volunteer)]
    public void Join_MemberCanJoinOpenEvent(JoinType joinAs)
    {
        var result = CreateService().Join("E002", "U002", joinAs, isGuest: false);

        Assert.True(result.Succeeded);
        Assert.Equal($"You joined as a {joinAs}.", result.Message);
        Assert.Equal(joinAs, FindRegistration("E002", "U002")!.joinType);
    }

    [Fact]
    public void Join_GuestIsAlwaysSavedAsParticipant()
    {
        var result = CreateService().Join("E002", "G001", JoinType.Volunteer, isGuest: true);

        Assert.True(result.Succeeded);
        Assert.Equal(JoinType.Participant, FindRegistration("E002", "G001")!.joinType);
    }

    [Fact]
    public void Join_UnknownEventIsNotFound()
    {
        var result = CreateService().Join("E999", "U002", JoinType.Participant, isGuest: false);

        Assert.Equal(ResultStatus.NotFound, result.Status);
    }

    [Theory]
    [InlineData(EventStatus.Closed)]
    [InlineData(EventStatus.Done)]
    public void Join_RejectedWhenRegistrationIsNotOpen(EventStatus status)
    {
        using (var db = testDb.NewContext())
        {
            db.Events.Find("E002")!.eventStatus = status;
            db.SaveChanges();
        }

        var result = CreateService().Join("E002", "U002", JoinType.Participant, isGuest: false);

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Equal("Registration for this event is not open.", result.Message);
        Assert.Null(FindRegistration("E002", "U002"));
    }

    [Fact]
    public void Join_RejectedWhenParticipantSlotsAreFull()
    {
        SetSlots("E002", participants: 1, volunteers: 10);   // U001 already took the only participant slot

        var result = CreateService().Join("E002", "U002", JoinType.Participant, isGuest: false);

        Assert.Equal("No Participant slots left for this event.", result.Message);
        Assert.Null(FindRegistration("E002", "U002"));
    }

    [Fact]
    public void Join_RejectedWhenVolunteerSlotsAreFull()
    {
        SetSlots("E002", participants: 30, volunteers: 1);   // U003 already took the only volunteer slot

        var result = CreateService().Join("E002", "U002", JoinType.Volunteer, isGuest: false);

        Assert.Equal("No Volunteer slots left for this event.", result.Message);
        Assert.Null(FindRegistration("E002", "U002"));
    }

    [Fact]
    public void Join_FullVolunteerSlotsDoNotBlockParticipants()
    {
        SetSlots("E002", participants: 30, volunteers: 1);

        Assert.True(CreateService().Join("E002", "U002", JoinType.Participant, isGuest: false).Succeeded);
    }

    [Fact]
    public void Join_GuestIsBlockedByFullParticipantSlotsEvenWhenAskingToVolunteer()
    {
        SetSlots("E002", participants: 1, volunteers: 10);

        var result = CreateService().Join("E002", "G001", JoinType.Volunteer, isGuest: true);

        Assert.Equal("No Participant slots left for this event.", result.Message);
    }

    [Fact]
    public void Join_LastSlotCanBeTaken()
    {
        SetSlots("E002", participants: 2, volunteers: 10);   // 1 taken, 1 left

        Assert.True(CreateService().Join("E002", "U002", JoinType.Participant, isGuest: false).Succeeded);
    }

    [Theory]
    [InlineData("U001", JoinType.Participant)]
    [InlineData("U001", JoinType.Volunteer)]   // already joined as a participant, cannot also volunteer
    [InlineData("U003", JoinType.Participant)]
    public void Join_RejectedWhenAlreadyRegistered(string userId, JoinType joinAs)
    {
        var result = CreateService().Join("E002", userId, joinAs, isGuest: false);

        Assert.Equal("You have already registered for this event.", result.Message);

        using var db = testDb.NewContext();
        Assert.Single(db.Registration.Where(r => r.eventID == "E002" && r.userID == userId));
    }

    // ---------- guests ----------

    [Fact]
    public void FindOrCreateGuest_CreatesNewGuestWithNextId()
    {
        var result = CreateService().FindOrCreateGuest("  Juan Dela Cruz ", " juan@email.com ");

        Assert.True(result.Succeeded);
        Assert.Equal("G002", result.Guest!.userID);

        using var db = testDb.NewContext();
        var saved = db.Users.Find("G002")!;
        Assert.Equal("Juan Dela Cruz", saved.fullName);
        Assert.Equal("juan@email.com", saved.emailAddress);
        Assert.Equal(AccountRoles.Guest, saved.accountRole);
    }

    [Fact]
    public void FindOrCreateGuest_ReusesExistingGuestProfile()
    {
        var result = CreateService().FindOrCreateGuest("Liza R.", "liza.ramos@email.com");

        Assert.True(result.Succeeded);
        Assert.Equal("G001", result.Guest!.userID);

        using var db = testDb.NewContext();
        Assert.Equal(6, db.Users.Count());   // nobody new was added
    }

    [Theory]
    [InlineData("maria.santos@email.com")]   // member
    [InlineData("paolo.mendoza@email.com")]  // officer
    [InlineData("rafael.garcia@email.com")]  // developer
    public void FindOrCreateGuest_RejectsEmailOfRegisteredAccount(string email)
    {
        var result = CreateService().FindOrCreateGuest("Someone", email);

        Assert.False(result.Succeeded);
        Assert.Equal("This email belongs to a registered account. Please log in instead.", result.Message);
        Assert.Null(result.Guest);
    }

    [Theory]
    [InlineData("", "juan@email.com")]
    [InlineData("   ", "juan@email.com")]
    [InlineData(null, "juan@email.com")]
    [InlineData("Juan", "")]
    [InlineData("Juan", null)]
    public void FindOrCreateGuest_RejectsMissingNameOrEmail(string? fullName, string? email)
    {
        var result = CreateService().FindOrCreateGuest(fullName, email);

        Assert.False(result.Succeeded);
        Assert.Equal("Please enter your full name and email (up to 100 characters each).", result.Message);
    }

    [Fact]
    public void FindOrCreateGuest_RejectsTooLongNameOrEmail()
    {
        var longText = new string('a', 101);

        Assert.False(CreateService().FindOrCreateGuest(longText, "juan@email.com").Succeeded);
        Assert.False(CreateService().FindOrCreateGuest("Juan", longText + "@email.com").Succeeded);
        Assert.True(CreateService().FindOrCreateGuest(new string('a', 100), "juan@email.com").Succeeded);
    }

    [Fact]
    public void NewGuest_CanThenJoinAnEvent()
    {
        var guest = CreateService().FindOrCreateGuest("Juan Dela Cruz", "juan@email.com").Guest!;

        var result = CreateService().Join("E002", guest.userID, JoinType.Participant, isGuest: true);

        Assert.True(result.Succeeded);
        Assert.NotNull(FindRegistration("E002", "G002"));
    }

    [Theory]
    [InlineData(new string[0], "G001")]
    [InlineData(new[] { "U001", "U020" }, "G001")]           // member IDs are ignored
    [InlineData(new[] { "G001" }, "G002")]
    [InlineData(new[] { "G001", "G009", "G003" }, "G010")]   // highest + 1, not count + 1
    [InlineData(new[] { "G001", "Gabc", "X999" }, "G002")]   // odd IDs are skipped
    public void NextGuestId_IsHighestGuestNumberPlusOne(string[] existing, string expected)
    {
        Assert.Equal(expected, EventRegistrationService.NextGuestId(existing));
    }
}

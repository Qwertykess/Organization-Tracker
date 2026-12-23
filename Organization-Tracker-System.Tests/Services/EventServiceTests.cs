using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.Services;
using Organization_Tracker_System.Tests.Helpers;
using Organization_Tracker_System.ViewModels;

namespace Organization_Tracker_System.Tests.Services;

[TestFixture]
public class EventServiceTests
{
    private TestDb testDb = null!;

    [SetUp]
    public void SetUp()
    {
        testDb = new TestDb();   // fresh sample data before every test
    }

    private EventService CreateService() => new(testDb.NewContext());

    private static EventItem ValidEvent(string name = "Coding Bootcamp") => new()
    {
        eventName = name,
        eventDescription = "A test event",
        eventStatus = EventStatus.Open,
        eventDate = new DateOnly(2027, 1, 15),
        startTime = new TimeOnly(9, 0),
        endTime = new TimeOnly(12, 0),
        participantSlots = 20,
        volunteerSlots = 3,
        hosts = ["Host A", "Host B"]
    };

    // ---------- reading ----------

    [Test]
    public void GetEvents_ReturnsOldestFirst_ByDefault()
    {
        // Arrange
        var service = CreateService();

        // Act
        var events = service.GetEvents();

        // Assert
        Assert.That(events.Select(e => e.eventID), Is.EqualTo(new[] { "E001", "E002" }));
    }

    [Test]
    public void GetEvents_ReturnsNewestFirst_WhenAsked()
    {
        // Arrange
        var service = CreateService();

        // Act
        var events = service.GetEvents(newestFirst: true);

        // Assert
        Assert.That(events.Select(e => e.eventID), Is.EqualTo(new[] { "E002", "E001" }));
    }

    [Test]
    public void GetEvent_IncludesHostsAndRegistrationCounts()
    {
        // Arrange
        var service = CreateService();

        // Act
        var ev = service.GetEvent("E001");

        // Assert
        Assert.That(ev, Is.Not.Null);
        Assert.That(ev!.eventName, Is.EqualTo("Intro to Python Workshop"));
        Assert.That(ev.hosts.Order(), Is.EqualTo(new[] { "Bea Villanueva", "Paolo Mendoza" }));
        Assert.That(ev.Participants, Is.EqualTo(3));   // U002, U003, G001
        Assert.That(ev.Volunteers, Is.EqualTo(1));     // U001
        Assert.That(ev.ParticipantsLeft, Is.EqualTo(37));
    }

    [Test]
    public void GetEvent_ReturnsNull_WhenEventDoesNotExist()
    {
        // Arrange
        var service = CreateService();

        // Act
        var ev = service.GetEvent("E999");

        // Assert
        Assert.That(ev, Is.Null);
    }

    [Test]
    public void GetRegisteredUsers_ReturnsEveryoneRegisteredForTheEvent()
    {
        // Arrange
        var service = CreateService();

        // Act
        var users = service.GetRegisteredUsers("E001");

        // Assert
        Assert.That(users.Select(u => u.userID).Order(), Is.EqualTo(new[] { "G001", "U001", "U002", "U003" }));
    }

    // ---------- creating and editing ----------

    [Test]
    public void SaveEvent_New_GetsNextIdAndCreator()
    {
        // Arrange
        var model = ValidEvent();

        // Act
        var result = CreateService().SaveEvent(model, "U010");

        // Assert
        Assert.That(result.Succeeded, Is.True);
        Assert.That(result.Message, Is.EqualTo("Event saved."));

        using var db = testDb.NewContext();
        var saved = db.Events.Find("E003");
        Assert.That(saved, Is.Not.Null);
        Assert.That(saved!.eventName, Is.EqualTo("Coding Bootcamp"));
        Assert.That(saved.createdBy, Is.EqualTo("U010"));
        Assert.That(db.HostedEvents.Count(h => h.eventID == "E003"), Is.EqualTo(2));
    }

    [Test]
    public void SaveEvent_TrimsNameAndIgnoresDuplicateHosts()
    {
        // Arrange
        var model = ValidEvent("  Spaced Name  ");
        model.hosts = ["Host A", "Host A", "Host B"];

        // Act
        CreateService().SaveEvent(model, "U010");

        // Assert
        using var db = testDb.NewContext();
        Assert.That(db.Events.Find("E003")!.eventName, Is.EqualTo("Spaced Name"));
        Assert.That(db.HostedEvents.Count(h => h.eventID == "E003"), Is.EqualTo(2));
    }

    [Test]
    public void SaveEvent_Edit_UpdatesFieldsAndReplacesHosts()
    {
        // Arrange
        var model = ValidEvent("Advanced Python Workshop");
        model.eventID = "E001";
        model.hosts = ["New Host"];

        // Act
        var result = CreateService().SaveEvent(model, "U010");

        // Assert
        Assert.That(result.Succeeded, Is.True);
        using var db = testDb.NewContext();
        Assert.That(db.Events.Find("E001")!.eventName, Is.EqualTo("Advanced Python Workshop"));
        Assert.That(db.HostedEvents.Where(h => h.eventID == "E001").Select(h => h.hostName), Is.EqualTo(new[] { "New Host" }));
        Assert.That(db.Events.Count(), Is.EqualTo(2));   // no new event was added
    }

    [Test]
    public void SaveEvent_Edit_ReturnsNotFound_WhenEventDoesNotExist()
    {
        // Arrange
        var model = ValidEvent();
        model.eventID = "E999";

        // Act
        var result = CreateService().SaveEvent(model, "U010");

        // Assert
        Assert.That(result.Status, Is.EqualTo(ResultStatus.NotFound));
    }

    [Test]
    public void SaveEvent_Edit_KeepsHostsThatAreStillListed()
    {
        // Arrange: E001 has Paolo Mendoza and Bea Villanueva
        var model = CreateService().GetEvent("E001")!;
        model.hosts = ["Paolo Mendoza", "New Host"];

        // Act
        var result = CreateService().SaveEvent(model, "U010");

        // Assert
        Assert.That(result.Succeeded, Is.True);
        using var db = testDb.NewContext();
        Assert.That(db.HostedEvents.Where(h => h.eventID == "E001").Select(h => h.hostName).Order(),
            Is.EqualTo(new[] { "New Host", "Paolo Mendoza" }));
    }

    // ---------- two officers editing the same event ----------

    [Test]
    public void SaveEvent_Edit_ReturnsConflict_WhenAnotherOfficerSavedFirst()
    {
        // Arrange: two officers open the edit form for E001
        var paoloForm = CreateService().GetEvent("E001")!;
        var rafaelForm = CreateService().GetEvent("E001")!;
        paoloForm.eventName = "Paolo's Name";
        rafaelForm.eventName = "Rafael's Name";
        CreateService().SaveEvent(paoloForm, "U010");

        // Act: Rafael saves the form he opened before Paolo's save
        var result = CreateService().SaveEvent(rafaelForm, "U020");

        // Assert: Rafael is warned and Paolo's save is kept
        Assert.That(result.Status, Is.EqualTo(ResultStatus.Conflict));
        Assert.That(result.Message, Does.StartWith("Another officer changed this event"));
        using var db = testDb.NewContext();
        Assert.That(db.Events.Find("E001")!.eventName, Is.EqualTo("Paolo's Name"));
    }

    [Test]
    public void SaveEvent_Edit_ReturnsConflict_WhenTheOtherOfficerOnlyChangedHosts()
    {
        // Arrange
        var paoloForm = CreateService().GetEvent("E001")!;
        var rafaelForm = CreateService().GetEvent("E001")!;
        paoloForm.hosts = ["Only Paolo"];
        CreateService().SaveEvent(paoloForm, "U010");

        // Act
        var result = CreateService().SaveEvent(rafaelForm, "U020");

        // Assert: Paolo's host list is not overwritten by Rafael's old one
        Assert.That(result.Status, Is.EqualTo(ResultStatus.Conflict));
        using var db = testDb.NewContext();
        Assert.That(db.HostedEvents.Where(h => h.eventID == "E001").Select(h => h.hostName), Is.EqualTo(new[] { "Only Paolo" }));
    }

    [Test]
    public void SaveEvent_Edit_Succeeds_AfterReloadingTheForm()
    {
        // Arrange
        var firstForm = CreateService().GetEvent("E001")!;
        CreateService().SaveEvent(firstForm, "U010");
        var reloadedForm = CreateService().GetEvent("E001")!;
        reloadedForm.eventName = "Second Save";

        // Act
        var result = CreateService().SaveEvent(reloadedForm, "U020");

        // Assert
        Assert.That(result.Succeeded, Is.True);
        Assert.That(reloadedForm.version, Is.Not.EqualTo(firstForm.version));   // every save gives a new version
        using var db = testDb.NewContext();
        Assert.That(db.Events.Find("E001")!.eventName, Is.EqualTo("Second Save"));
    }

    [Test]
    public void SaveEvent_Edit_ReturnsConflict_WhenAnotherSaveLandsBetweenLoadingAndSaving()
    {
        // Arrange: Rafael's request has already loaded E001...
        using var rafaelDb = testDb.NewContext();
        var rafaelForm = new EventService(rafaelDb).GetEvent("E001")!;
        rafaelForm.eventName = "Rafael's Name";
        // ...then Paolo's save lands before Rafael's request saves
        var paoloForm = CreateService().GetEvent("E001")!;
        paoloForm.eventName = "Paolo's Name";
        CreateService().SaveEvent(paoloForm, "U010");

        // Act: the version check passes on Rafael's stale copy, so the database has to catch it
        var result = new EventService(rafaelDb).SaveEvent(rafaelForm, "U020");

        // Assert
        Assert.That(result.Status, Is.EqualTo(ResultStatus.Conflict));
        using var db = testDb.NewContext();
        Assert.That(db.Events.Find("E001")!.eventName, Is.EqualTo("Paolo's Name"));
    }

    private static readonly object[] InvalidEvents =
    [
        //            name,   start, end, participant slots, volunteer slots
        new object[] { "",       9,  12,  10,  2 },   // no name
        new object[] { "   ",    9,  12,  10,  2 },   // only spaces
        new object[] { "Event", 12,   9,  10,  2 },   // ends before it starts
        new object[] { "Event",  9,   9,  10,  2 },   // ends when it starts
        new object[] { "Event",  9,  12,  -1,  2 },   // negative participant slots
        new object[] { "Event",  9,  12,  10, -1 },   // negative volunteer slots
    ];

    [TestCaseSource(nameof(InvalidEvents))]
    public void SaveEvent_RejectsInvalidEvent_AndSavesNothing(string name, int start, int end, int participants, int volunteers)
    {
        // Arrange
        var model = ValidEvent(name);
        model.startTime = new TimeOnly(start, 0);
        model.endTime = new TimeOnly(end, 0);
        model.participantSlots = participants;
        model.volunteerSlots = volunteers;

        // Act
        var result = CreateService().SaveEvent(model, "U010");

        // Assert
        Assert.That(result.Status, Is.EqualTo(ResultStatus.Invalid));
        Assert.That(result.Message, Is.EqualTo("Event not saved: check the name, the times and the slots."));
        using var db = testDb.NewContext();
        Assert.That(db.Events.Count(), Is.EqualTo(2));
    }

    // ---------- deleting ----------

    [Test]
    public void DeleteEvent_RemovesTheEvent()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.DeleteEvent("E002");

        // Assert
        Assert.That(result.Succeeded, Is.True);
        using var db = testDb.NewContext();
        Assert.That(db.Events.Find("E002"), Is.Null);
    }

    [Test]
    public void DeleteEvent_ReturnsNotFound_WhenEventDoesNotExist()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.DeleteEvent("E999");

        // Assert
        Assert.That(result.Status, Is.EqualTo(ResultStatus.NotFound));
    }

    // ---------- event IDs ----------

    [TestCase(new string[0], "E001")]
    [TestCase(new[] { "E001", "E002" }, "E003")]
    [TestCase(new[] { "E001", "E009" }, "E010")]          // uses the highest, not the count
    [TestCase(new[] { "E005", "X100", "Eabc" }, "E006")]  // ignores IDs that are not E + number
    public void NextEventId_ReturnsHighestPlusOne(string[] existing, string expected)
    {
        // Arrange: the existing IDs come from the test case

        // Act
        var next = EventService.NextEventId(existing);

        // Assert
        Assert.That(next, Is.EqualTo(expected));
    }
}

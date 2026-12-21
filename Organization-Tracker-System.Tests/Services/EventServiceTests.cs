using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.Services;
using Organization_Tracker_System.Tests.Helpers;
using Organization_Tracker_System.ViewModels;

namespace Organization_Tracker_System.Tests.Services;

public class EventServiceTests
{
    private readonly TestDb testDb = new();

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

    [Fact]
    public void GetEvents_ReturnsOldestFirst_ByDefault()
    {
        var events = CreateService().GetEvents();

        Assert.Equal(["E001", "E002"], events.Select(e => e.eventID));
    }

    [Fact]
    public void GetEvents_ReturnsNewestFirst_WhenAsked()
    {
        var events = CreateService().GetEvents(newestFirst: true);

        Assert.Equal(["E002", "E001"], events.Select(e => e.eventID));
    }

    [Fact]
    public void GetEvent_IncludesHostsAndRegistrationCounts()
    {
        var ev = CreateService().GetEvent("E001");

        Assert.NotNull(ev);
        Assert.Equal("Intro to Python Workshop", ev.eventName);
        Assert.Equal(["Bea Villanueva", "Paolo Mendoza"], ev.hosts.Order());
        Assert.Equal(3, ev.Participants);   // U002, U003, G001
        Assert.Equal(1, ev.Volunteers);     // U001
        Assert.Equal(37, ev.ParticipantsLeft);
    }

    [Fact]
    public void GetEvent_ReturnsNull_WhenEventDoesNotExist()
    {
        Assert.Null(CreateService().GetEvent("E999"));
    }

    [Fact]
    public void GetRegisteredUsers_ReturnsEveryoneRegisteredForTheEvent()
    {
        var users = CreateService().GetRegisteredUsers("E001");

        Assert.Equal(["G001", "U001", "U002", "U003"], users.Select(u => u.userID).Order());
    }

    // ---------- creating and editing ----------

    [Fact]
    public void SaveEvent_New_GetsNextIdAndCreator()
    {
        var result = CreateService().SaveEvent(ValidEvent(), "U010");

        Assert.True(result.Succeeded);
        Assert.Equal("Event saved.", result.Message);

        using var db = testDb.NewContext();
        var saved = db.Events.Find("E003");
        Assert.NotNull(saved);
        Assert.Equal("Coding Bootcamp", saved.eventName);
        Assert.Equal("U010", saved.createdBy);
        Assert.Equal(2, db.HostedEvents.Count(h => h.eventID == "E003"));
    }

    [Fact]
    public void SaveEvent_TrimsNameAndIgnoresDuplicateHosts()
    {
        var model = ValidEvent("  Spaced Name  ");
        model.hosts = ["Host A", "Host A", "Host B"];

        CreateService().SaveEvent(model, "U010");

        using var db = testDb.NewContext();
        Assert.Equal("Spaced Name", db.Events.Find("E003")!.eventName);
        Assert.Equal(2, db.HostedEvents.Count(h => h.eventID == "E003"));
    }

    [Fact]
    public void SaveEvent_Edit_UpdatesFieldsAndReplacesHosts()
    {
        var model = ValidEvent("Advanced Python Workshop");
        model.eventID = "E001";
        model.hosts = ["New Host"];

        var result = CreateService().SaveEvent(model, "U010");

        Assert.True(result.Succeeded);
        using var db = testDb.NewContext();
        Assert.Equal("Advanced Python Workshop", db.Events.Find("E001")!.eventName);
        Assert.Equal(["New Host"], db.HostedEvents.Where(h => h.eventID == "E001").Select(h => h.hostName));
        Assert.Equal(2, db.Events.Count());   // no new event was added
    }

    [Fact]
    public void SaveEvent_Edit_ReturnsNotFound_WhenEventDoesNotExist()
    {
        var model = ValidEvent();
        model.eventID = "E999";

        var result = CreateService().SaveEvent(model, "U010");

        Assert.Equal(ResultStatus.NotFound, result.Status);
    }

    public static TheoryData<string, int, int, int, int> InvalidEvents => new()
    {
        // name,   start, end, participant slots, volunteer slots
        { "",       9,  12,  10,  2 },   // no name
        { "   ",    9,  12,  10,  2 },   // only spaces
        { "Event", 12,   9,  10,  2 },   // ends before it starts
        { "Event",  9,   9,  10,  2 },   // ends when it starts
        { "Event",  9,  12,  -1,  2 },   // negative participant slots
        { "Event",  9,  12,  10, -1 },   // negative volunteer slots
    };

    [Theory]
    [MemberData(nameof(InvalidEvents))]
    public void SaveEvent_RejectsInvalidEvent_AndSavesNothing(string name, int start, int end, int participants, int volunteers)
    {
        var model = ValidEvent(name);
        model.startTime = new TimeOnly(start, 0);
        model.endTime = new TimeOnly(end, 0);
        model.participantSlots = participants;
        model.volunteerSlots = volunteers;

        var result = CreateService().SaveEvent(model, "U010");

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Equal("Event not saved: check the name, the times and the slots.", result.Message);
        using var db = testDb.NewContext();
        Assert.Equal(2, db.Events.Count());
    }

    // ---------- deleting ----------

    [Fact]
    public void DeleteEvent_RemovesTheEvent()
    {
        var result = CreateService().DeleteEvent("E002");

        Assert.True(result.Succeeded);
        using var db = testDb.NewContext();
        Assert.Null(db.Events.Find("E002"));
    }

    [Fact]
    public void DeleteEvent_ReturnsNotFound_WhenEventDoesNotExist()
    {
        Assert.Equal(ResultStatus.NotFound, CreateService().DeleteEvent("E999").Status);
    }

    // ---------- event IDs ----------

    [Theory]
    [InlineData(new string[0], "E001")]
    [InlineData(new[] { "E001", "E002" }, "E003")]
    [InlineData(new[] { "E001", "E009" }, "E010")]          // uses the highest, not the count
    [InlineData(new[] { "E005", "X100", "Eabc" }, "E006")]  // ignores IDs that are not E + number
    public void NextEventId_ReturnsHighestPlusOne(string[] existing, string expected)
    {
        Assert.Equal(expected, EventService.NextEventId(existing));
    }
}

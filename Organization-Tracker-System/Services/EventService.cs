using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.ViewModels;

namespace Organization_Tracker_System.Services;

public class EventService(SystemDbContext db) : IEventService
{
    public List<EventItem> GetEvents(bool newestFirst = false)
    {
        var events = newestFirst
            ? db.Events.OrderByDescending(e => e.eventDate).ToList()
            : db.Events.OrderBy(e => e.eventDate).ToList();

        return events.Select(ToItem).ToList();
    }

    public EventItem? GetEvent(string id)
    {
        var e = db.Events.Find(id);
        return e == null ? null : ToItem(e);
    }

    public List<UserModel> GetRegisteredUsers(string eventId)
    {
        var users = new List<UserModel>();

        foreach (var reg in db.Registration.Where(r => r.eventID == eventId).ToList())
        {
            var user = db.Users.Find(reg.userID);
            if (user != null) users.Add(user);
        }

        return users;
    }

    public ServiceResult SaveEvent(EventItem model, string officerId)
    {
        var error = Validate(model);
        if (error != null) return ServiceResult.Invalid(error);

        EventModel? ev;

        if (string.IsNullOrEmpty(model.eventID))
        {
            // ADD
            ev = new EventModel { eventID = NextEventId(), createdBy = officerId };
            db.Events.Add(ev);
        }
        else
        {
            // EDIT
            ev = db.Events.Find(model.eventID);
            if (ev == null) return ServiceResult.NotFound();
        }

        ev.eventName = model.eventName.Trim();
        ev.eventDescription = model.eventDescription ?? "";
        ev.eventStatus = model.eventStatus;
        ev.eventDate = model.eventDate;
        ev.startTime = model.startTime;
        ev.endTime = model.endTime;
        ev.participantSlots = model.participantSlots;
        ev.volunteerSlots = model.volunteerSlots;

        // hosts: remove the old ones, save, then add the new list
        var oldHosts = db.HostedEvents.Where(h => h.eventID == ev.eventID).ToList();
        db.HostedEvents.RemoveRange(oldHosts);
        db.SaveChanges();

        foreach (var name in model.hosts.Distinct())
        {
            db.HostedEvents.Add(new EventHostModel { eventID = ev.eventID, hostName = name });
        }
        db.SaveChanges();

        return ServiceResult.Ok("Event saved.");
    }

    public ServiceResult DeleteEvent(string id)
    {
        var ev = db.Events.Find(id);
        if (ev == null) return ServiceResult.NotFound();

        db.Events.Remove(ev);
        db.SaveChanges();

        return ServiceResult.Ok("Event deleted.");
    }

    // returns an error message, or null if the event is fine
    public static string? Validate(EventItem model)
    {
        if (string.IsNullOrWhiteSpace(model.eventName) || model.endTime <= model.startTime
            || model.participantSlots < 0 || model.volunteerSlots < 0)
        {
            return "Event not saved: check the name, the times and the slots.";
        }
        return null;
    }

    // E001, E002, E003...
    public static string NextEventId(IEnumerable<string> existingIds)
    {
        int highest = 0;

        foreach (var id in existingIds)
        {
            if (id.StartsWith("E") && int.TryParse(id.Substring(1), out int number) && number > highest)
            {
                highest = number;
            }
        }

        return "E" + (highest + 1).ToString("000");
    }

    private string NextEventId() => NextEventId(db.Events.Select(e => e.eventID).ToList());

    private EventItem ToItem(EventModel e)
    {
        return new EventItem
        {
            eventID = e.eventID,
            eventName = e.eventName,
            eventDescription = e.eventDescription,
            eventStatus = e.eventStatus,
            eventDate = e.eventDate,
            startTime = e.startTime,
            endTime = e.endTime,
            participantSlots = e.participantSlots,
            volunteerSlots = e.volunteerSlots,
            hosts = db.HostedEvents.Where(h => h.eventID == e.eventID).Select(h => h.hostName).ToList(),
            Participants = db.Registration.Count(r => r.eventID == e.eventID && r.joinType == JoinType.Participant),
            Volunteers = db.Registration.Count(r => r.eventID == e.eventID && r.joinType == JoinType.Volunteer)
        };
    }
}

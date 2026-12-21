using Microsoft.EntityFrameworkCore;
using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;

namespace Organization_Tracker_System.Services;

public class EventRegistrationService(SystemDbContext db) : IEventRegistrationService
{
    public List<EventModel> GetEventsWithRegistrations()
    {
        return db.Events.AsNoTracking()
            .Include(e => e.registrations)
            .ToList();
    }

    public Dictionary<string, List<string>> GetHostsByEventId()
    {
        // load the rows first, then group them in memory (works the same on every database provider)
        return db.HostedEvents.AsNoTracking()
            .ToList()
            .GroupBy(h => h.eventID)
            .ToDictionary(g => g.Key, g => g.Select(h => h.hostName).ToList());
    }

    public EventModel? GetEvent(string id)
    {
        return db.Events.AsNoTracking()
            .Include(e => e.hosts)
            .Include(e => e.registrations)
            .FirstOrDefault(x => x.eventID == id);
    }

    public ServiceResult Join(string eventId, string userId, JoinType joinAs, bool isGuest)
    {
        var eventInfo = db.Events.Find(eventId);
        if (eventInfo == null) return ServiceResult.NotFound();

        if (isGuest) joinAs = JoinType.Participant;

        if (eventInfo.eventStatus != EventStatus.Open)
        {
            return ServiceResult.Invalid("Registration for this event is not open.");
        }

        int taken = db.Registration.Count(r => r.eventID == eventId && r.joinType == joinAs);
        int slots = joinAs == JoinType.Participant ? eventInfo.participantSlots : eventInfo.volunteerSlots;
        if (taken >= slots)
        {
            return ServiceResult.Invalid($"No {joinAs} slots left for this event.");
        }

        if (db.Registration.Any(r => r.eventID == eventId && r.userID == userId))
        {
            return ServiceResult.Invalid("You have already registered for this event.");
        }

        db.Registration.Add(new RegistrationModel { eventID = eventId, userID = userId, joinType = joinAs });
        db.SaveChanges();

        return ServiceResult.Ok($"You joined as a {joinAs}.");
    }

    public GuestResult FindOrCreateGuest(string? fullName, string? email)
    {
        fullName = (fullName ?? "").Trim();
        email = (email ?? "").Trim();

        if (fullName == "" || fullName.Length > 100 || email == "" || email.Length > 100)
        {
            return new GuestResult(false, "Please enter your full name and email (up to 100 characters each).");
        }

        var user = db.Users.FirstOrDefault(u => u.emailAddress == email);

        if (user != null && user.accountRole != AccountRoles.Guest)
        {
            return new GuestResult(false, "This email belongs to a registered account. Please log in instead.");
        }

        if (user == null)
        {
            user = new UserModel
            {
                userID = NextGuestId(db.Users.Select(u => u.userID).ToList()),
                fullName = fullName,
                emailAddress = email,
                accountRole = AccountRoles.Guest
            };
            db.Users.Add(user);
            db.SaveChanges();
        }

        return new GuestResult(true, "", user);
    }

    // Guest IDs are G + 3 digits. Member IDs (U...) are ignored.
    public static string NextGuestId(IEnumerable<string> existingIds)
    {
        int highest = 0;

        foreach (var id in existingIds)
        {
            if (id.StartsWith("G") && int.TryParse(id.Substring(1), out int number) && number > highest)
            {
                highest = number;
            }
        }

        return "G" + (highest + 1).ToString("000");   // G002, G003, ...
    }
}

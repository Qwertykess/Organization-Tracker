using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;

namespace Organization_Tracker_System.Services;

public record GuestResult(bool Succeeded, string Message, UserModel? Guest = null);

// The public events pages: browsing events and joining them as a member or a guest.
public interface IEventRegistrationService
{
    List<EventModel> GetEventsWithRegistrations();
    Dictionary<string, List<string>> GetHostsByEventId();
    EventModel? GetEvent(string id);   // with its hosts and registrations

    // Guests can only join as participants: joinAs is ignored when isGuest is true.
    ServiceResult Join(string eventId, string userId, JoinType joinAs, bool isGuest);

    // Finds the guest profile for this email, or creates a new one (G002, G003, ...).
    GuestResult FindOrCreateGuest(string? fullName, string? email);
}

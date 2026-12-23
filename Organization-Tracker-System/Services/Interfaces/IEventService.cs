using Organization_Tracker_System.Models;
using Organization_Tracker_System.ViewModels;

namespace Organization_Tracker_System.Services;

// Events: listing, creating, editing and deleting them.
public interface IEventService
{
    List<EventItem> GetEvents(bool newestFirst = false);
    EventItem? GetEvent(string id);
    List<UserModel> GetRegisteredUsers(string eventId);

    ServiceResult SaveEvent(EventItem model, string officerId);
    ServiceResult DeleteEvent(string id);
}

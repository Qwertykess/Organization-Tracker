using Organization_Tracker_System.ViewModels;

namespace Organization_Tracker_System.Services;

// Accepted members and their event history (joined, attended, contributions).
public interface IMemberService
{
    List<MemberRow> GetMembers();
    MemberRow? GetMember(string userId);
}

using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.ViewModels;

namespace Organization_Tracker_System.Services;

public class MemberService(SystemDbContext db) : IMemberService
{
    // only accepted accounts whose role is Member
    public List<MemberRow> GetMembers()
    {
        var members = new List<MemberRow>();

        var accounts = db.UserAccount.Where(a => a.accountStatus == AccountStatus.Accepted).ToList();
        foreach (var account in accounts)
        {
            var user = db.Users.Find(account.userID);
            if (user == null || user.accountRole != AccountRoles.Member) continue;

            members.Add(ToRow(user));
        }

        return members.OrderBy(m => m.fullName).ToList();
    }

    public MemberRow? GetMember(string userId)
    {
        var user = db.Users.Find(userId);
        return user == null ? null : ToRow(user);
    }

    private MemberRow ToRow(UserModel user) => new()
    {
        userID = user.userID,
        fullName = user.fullName,
        emailAddress = user.emailAddress,
        History = BuildHistory(user.userID)
    };

    // the events one user joined, with attendance and contributions
    private List<HistoryRow> BuildHistory(string userId)
    {
        var history = new List<HistoryRow>();

        foreach (var reg in db.Registration.Where(r => r.userID == userId).ToList())
        {
            var ev = db.Events.Find(reg.eventID);
            if (ev == null) continue;

            var row = new HistoryRow
            {
                eventName = ev.eventName,
                eventDate = ev.eventDate,
                joinType = reg.joinType
            };

            // attendance is empty until an officer records it
            var attendance = db.Attendance.Find(reg.userID, reg.eventID);
            if (attendance != null) row.attendanceStatus = attendance.attendanceStatus;

            row.contributions = db.Contribution
                .Where(c => c.userID == reg.userID && c.eventID == reg.eventID && c.contribution != "None")
                .Select(c => c.contribution)
                .ToList();

            history.Add(row);
        }

        return history.OrderByDescending(h => h.eventDate).ToList();
    }
}

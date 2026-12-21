using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.ViewModels;

namespace Organization_Tracker_System.Services;

public class AccountApprovalService(SystemDbContext db) : IAccountApprovalService
{
    // accounts that verified their email but are not accepted yet
    public List<AccountRow> GetPendingAccounts() => GetAccounts(AccountStatus.Pending_Verification);

    public List<AccountRow> GetAcceptedAccounts() => GetAccounts(AccountStatus.Accepted);

    public ServiceResult AcceptAccount(string userId, string? officerId)
    {
        var account = db.UserAccount.Find(userId);
        if (account == null) return ServiceResult.NotFound();

        account.accountStatus = AccountStatus.Accepted;
        account.dateAccepted = DateOnly.FromDateTime(DateTime.Today);
        account.acceptedBy = officerId;

        db.SaveChanges();
        return ServiceResult.Ok("Account accepted.");
    }

    // officers only handle members; officers and developers are changed on the developer page
    public ServiceResult ChangeMemberRole(string userId, AccountRoles role)
    {
        var user = db.Users.Find(userId);
        if (user == null) return ServiceResult.NotFound();

        if (user.accountRole != AccountRoles.Member || role != AccountRoles.Member)
            return ServiceResult.Forbidden();

        user.accountRole = role;
        db.SaveChanges();
        return ServiceResult.Ok($"Role changed to {role}.");
    }

    private List<AccountRow> GetAccounts(AccountStatus status)
    {
        var rows = new List<AccountRow>();

        foreach (var account in db.UserAccount.Where(a => a.accountStatus == status).ToList())
        {
            var user = db.Users.Find(account.userID);
            if (user == null) continue;

            rows.Add(new AccountRow
            {
                userID = user.userID,
                fullName = user.fullName,
                emailAddress = user.emailAddress,
                accountRole = user.accountRole,
                accountStatus = account.accountStatus
            });
        }

        return rows;
    }
}

using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.ViewModels;

namespace Organization_Tracker_System.Services;

// Accepting new accounts and changing roles.
public interface IAccountApprovalService
{
    List<AccountRow> GetPendingAccounts();
    List<AccountRow> GetAcceptedAccounts();

    ServiceResult AcceptAccount(string userId, string? officerId);
    ServiceResult ChangeMemberRole(string userId, AccountRoles role);   // officer page

    // Developer page: any role except Guest, but never your own.
    ServiceResult ChangeAnyRole(string userId, AccountRoles role, string? developerId);
}

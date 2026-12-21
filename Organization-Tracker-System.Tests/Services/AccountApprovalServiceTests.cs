using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.Services;
using Organization_Tracker_System.Tests.Helpers;

namespace Organization_Tracker_System.Tests.Services;

public class AccountApprovalServiceTests
{
    private readonly TestDb testDb = new();

    public AccountApprovalServiceTests()
    {
        // one account that verified its email and is waiting to be accepted
        using var setup = testDb.NewContext();
        setup.Users.Add(new UserModel { userID = "U004", fullName = "Pending Person", emailAddress = "pending@email.com", accountRole = AccountRoles.Member });
        setup.UserAccount.Add(new UserAccountModel { userID = "U004", isEmailVerified = true, accountStatus = AccountStatus.Pending_Verification });
        setup.SaveChanges();
    }

    private AccountApprovalService CreateService() => new(testDb.NewContext());

    [Fact]
    public void GetPendingAccounts_ListsOnlyPendingAccounts()
    {
        var pending = CreateService().GetPendingAccounts();

        var row = Assert.Single(pending);
        Assert.Equal("U004", row.userID);
        Assert.Equal(AccountStatus.Pending_Verification, row.accountStatus);
    }

    [Fact]
    public void GetAcceptedAccounts_ListsTheFiveSampleAccounts()
    {
        var accepted = CreateService().GetAcceptedAccounts();

        Assert.Equal(["U001", "U002", "U003", "U010", "U020"], accepted.Select(a => a.userID).Order());
    }

    [Fact]
    public void AcceptAccount_SetsStatusAcceptedByAndDate()
    {
        var result = CreateService().AcceptAccount("U004", "U010");

        Assert.True(result.Succeeded);
        using var db = testDb.NewContext();
        var account = db.UserAccount.Find("U004")!;
        Assert.Equal(AccountStatus.Accepted, account.accountStatus);
        Assert.Equal("U010", account.acceptedBy);
        Assert.Equal(DateOnly.FromDateTime(DateTime.Today), account.dateAccepted);
    }

    [Fact]
    public void AcceptAccount_MovesAccountFromPendingToAccepted()
    {
        CreateService().AcceptAccount("U004", "U010");

        var service = CreateService();
        Assert.Empty(service.GetPendingAccounts());
        Assert.Contains(service.GetAcceptedAccounts(), a => a.userID == "U004");
    }

    [Fact]
    public void AcceptAccount_ReturnsNotFound_WhenAccountDoesNotExist()
    {
        Assert.Equal(ResultStatus.NotFound, CreateService().AcceptAccount("U999", "U010").Status);
    }

    [Theory]
    [InlineData("U010", AccountRoles.Member)]      // an officer can't be changed by an officer
    [InlineData("U020", AccountRoles.Member)]      // neither can a developer
    [InlineData("U001", AccountRoles.Officer)]     // a member can't be promoted by an officer
    [InlineData("U001", AccountRoles.Developer)]
    public void ChangeMemberRole_IsForbidden_OutsideMemberRole(string userId, AccountRoles role)
    {
        var result = CreateService().ChangeMemberRole(userId, role);

        Assert.Equal(ResultStatus.Forbidden, result.Status);
        using var db = testDb.NewContext();
        Assert.NotEqual(role, db.Users.Find(userId)!.accountRole);   // unchanged
    }

    [Fact]
    public void ChangeMemberRole_AllowsMemberToMember()
    {
        var result = CreateService().ChangeMemberRole("U001", AccountRoles.Member);

        Assert.True(result.Succeeded);
        Assert.Equal("Role changed to Member.", result.Message);
    }

    [Fact]
    public void ChangeMemberRole_ReturnsNotFound_WhenUserDoesNotExist()
    {
        Assert.Equal(ResultStatus.NotFound, CreateService().ChangeMemberRole("U999", AccountRoles.Member).Status);
    }

    // ---------- developer page: ChangeAnyRole (Rafael U020 is the developer) ----------

    [Theory]
    [InlineData("U001", AccountRoles.Officer)]     // promote a member
    [InlineData("U001", AccountRoles.Developer)]
    [InlineData("U010", AccountRoles.Member)]      // demote an officer
    [InlineData("U010", AccountRoles.Developer)]
    [InlineData("U001", AccountRoles.Member)]      // same role is fine
    public void ChangeAnyRole_SavesTheNewRole(string userId, AccountRoles role)
    {
        var result = CreateService().ChangeAnyRole(userId, role, "U020");

        Assert.True(result.Succeeded);
        Assert.Equal($"Role changed to {role}.", result.Message);
        using var db = testDb.NewContext();
        Assert.Equal(role, db.Users.Find(userId)!.accountRole);
    }

    [Fact]
    public void ChangeAnyRole_CanChangeAnotherDeveloper()
    {
        using (var db = testDb.NewContext())
        {
            db.Users.Find("U010")!.accountRole = AccountRoles.Developer;
            db.SaveChanges();
        }

        Assert.True(CreateService().ChangeAnyRole("U010", AccountRoles.Officer, "U020").Succeeded);
    }

    [Theory]
    [InlineData(AccountRoles.Member)]
    [InlineData(AccountRoles.Officer)]
    [InlineData(AccountRoles.Developer)]
    public void ChangeAnyRole_CannotChangeYourOwnRole(AccountRoles role)
    {
        var result = CreateService().ChangeAnyRole("U020", role, "U020");

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Equal("You cannot change your own role.", result.Message);
        using var db = testDb.NewContext();
        Assert.Equal(AccountRoles.Developer, db.Users.Find("U020")!.accountRole);
    }

    [Theory]
    [InlineData(AccountRoles.Guest)]
    [InlineData((AccountRoles)99)]   // a number that is not a role
    [InlineData((AccountRoles)(-1))]
    public void ChangeAnyRole_IsForbidden_ForGuestOrUnknownRole(AccountRoles role)
    {
        var result = CreateService().ChangeAnyRole("U001", role, "U020");

        Assert.Equal(ResultStatus.Forbidden, result.Status);
        using var db = testDb.NewContext();
        Assert.Equal(AccountRoles.Member, db.Users.Find("U001")!.accountRole);
    }

    [Fact]
    public void ChangeAnyRole_ReturnsNotFound_WhenUserDoesNotExist()
    {
        Assert.Equal(ResultStatus.NotFound, CreateService().ChangeAnyRole("U999", AccountRoles.Member, "U020").Status);
    }
}

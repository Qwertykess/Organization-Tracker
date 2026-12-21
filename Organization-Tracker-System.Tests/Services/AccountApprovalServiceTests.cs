using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.Services;
using Organization_Tracker_System.Tests.Helpers;

namespace Organization_Tracker_System.Tests.Services;

[TestFixture]
public class AccountApprovalServiceTests
{
    private TestDb testDb = null!;

    [SetUp]
    public void SetUp()
    {
        // fresh sample data before every test,
        // plus one account that verified its email and is waiting to be accepted
        testDb = new TestDb();
        using var setup = testDb.NewContext();
        setup.Users.Add(new UserModel { userID = "U004", fullName = "Pending Person", emailAddress = "pending@email.com", accountRole = AccountRoles.Member });
        setup.UserAccount.Add(new UserAccountModel { userID = "U004", isEmailVerified = true, accountStatus = AccountStatus.Pending_Verification });
        setup.SaveChanges();
    }

    private AccountApprovalService CreateService() => new(testDb.NewContext());

    [Test]
    public void GetPendingAccounts_ListsOnlyPendingAccounts()
    {
        // Arrange
        var service = CreateService();

        // Act
        var pending = service.GetPendingAccounts();

        // Assert
        Assert.That(pending, Has.Count.EqualTo(1));
        Assert.That(pending[0].userID, Is.EqualTo("U004"));
        Assert.That(pending[0].accountStatus, Is.EqualTo(AccountStatus.Pending_Verification));
    }

    [Test]
    public void GetAcceptedAccounts_ListsTheFiveSampleAccounts()
    {
        // Arrange
        var service = CreateService();

        // Act
        var accepted = service.GetAcceptedAccounts();

        // Assert
        Assert.That(accepted.Select(a => a.userID).Order(), Is.EqualTo(new[] { "U001", "U002", "U003", "U010", "U020" }));
    }

    [Test]
    public void AcceptAccount_SetsStatusAcceptedByAndDate()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.AcceptAccount("U004", "U010");

        // Assert
        Assert.That(result.Succeeded, Is.True);
        using var db = testDb.NewContext();
        var account = db.UserAccount.Find("U004")!;
        Assert.That(account.accountStatus, Is.EqualTo(AccountStatus.Accepted));
        Assert.That(account.acceptedBy, Is.EqualTo("U010"));
        Assert.That(account.dateAccepted, Is.EqualTo(DateOnly.FromDateTime(DateTime.Today)));
    }

    [Test]
    public void AcceptAccount_MovesAccountFromPendingToAccepted()
    {
        // Arrange
        CreateService().AcceptAccount("U004", "U010");

        // Act
        var service = CreateService();
        var pending = service.GetPendingAccounts();
        var accepted = service.GetAcceptedAccounts();

        // Assert
        Assert.That(pending, Is.Empty);
        Assert.That(accepted.Select(a => a.userID), Does.Contain("U004"));
    }

    [Test]
    public void AcceptAccount_ReturnsNotFound_WhenAccountDoesNotExist()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.AcceptAccount("U999", "U010");

        // Assert
        Assert.That(result.Status, Is.EqualTo(ResultStatus.NotFound));
    }

    // ---------- officer page: ChangeMemberRole ----------

    [TestCase("U010", AccountRoles.Member)]      // an officer can't be changed by an officer
    [TestCase("U020", AccountRoles.Member)]      // neither can a developer
    [TestCase("U001", AccountRoles.Officer)]     // a member can't be promoted by an officer
    [TestCase("U001", AccountRoles.Developer)]
    public void ChangeMemberRole_IsForbidden_OutsideMemberRole(string userId, AccountRoles role)
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.ChangeMemberRole(userId, role);

        // Assert
        Assert.That(result.Status, Is.EqualTo(ResultStatus.Forbidden));
        using var db = testDb.NewContext();
        Assert.That(db.Users.Find(userId)!.accountRole, Is.Not.EqualTo(role));   // unchanged
    }

    [Test]
    public void ChangeMemberRole_AllowsMemberToMember()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.ChangeMemberRole("U001", AccountRoles.Member);

        // Assert
        Assert.That(result.Succeeded, Is.True);
        Assert.That(result.Message, Is.EqualTo("Role changed to Member."));
    }

    [Test]
    public void ChangeMemberRole_ReturnsNotFound_WhenUserDoesNotExist()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.ChangeMemberRole("U999", AccountRoles.Member);

        // Assert
        Assert.That(result.Status, Is.EqualTo(ResultStatus.NotFound));
    }

    // ---------- developer page: ChangeAnyRole (Rafael U020 is the developer) ----------

    [TestCase("U001", AccountRoles.Officer)]     // promote a member
    [TestCase("U001", AccountRoles.Developer)]
    [TestCase("U010", AccountRoles.Member)]      // demote an officer
    [TestCase("U010", AccountRoles.Developer)]
    [TestCase("U001", AccountRoles.Member)]      // same role is fine
    public void ChangeAnyRole_SavesTheNewRole(string userId, AccountRoles role)
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.ChangeAnyRole(userId, role, "U020");

        // Assert
        Assert.That(result.Succeeded, Is.True);
        Assert.That(result.Message, Is.EqualTo($"Role changed to {role}."));
        using var db = testDb.NewContext();
        Assert.That(db.Users.Find(userId)!.accountRole, Is.EqualTo(role));
    }

    [Test]
    public void ChangeAnyRole_CanChangeAnotherDeveloper()
    {
        // Arrange: make Paolo a developer too
        using (var db = testDb.NewContext())
        {
            db.Users.Find("U010")!.accountRole = AccountRoles.Developer;
            db.SaveChanges();
        }

        // Act
        var result = CreateService().ChangeAnyRole("U010", AccountRoles.Officer, "U020");

        // Assert
        Assert.That(result.Succeeded, Is.True);
    }

    [TestCase(AccountRoles.Member)]
    [TestCase(AccountRoles.Officer)]
    [TestCase(AccountRoles.Developer)]
    public void ChangeAnyRole_CannotChangeYourOwnRole(AccountRoles role)
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.ChangeAnyRole("U020", role, "U020");

        // Assert
        Assert.That(result.Status, Is.EqualTo(ResultStatus.Invalid));
        Assert.That(result.Message, Is.EqualTo("You cannot change your own role."));
        using var db = testDb.NewContext();
        Assert.That(db.Users.Find("U020")!.accountRole, Is.EqualTo(AccountRoles.Developer));
    }

    [TestCase(AccountRoles.Guest)]
    [TestCase((AccountRoles)99)]   // a number that is not a role
    [TestCase((AccountRoles)(-1))]
    public void ChangeAnyRole_IsForbidden_ForGuestOrUnknownRole(AccountRoles role)
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.ChangeAnyRole("U001", role, "U020");

        // Assert
        Assert.That(result.Status, Is.EqualTo(ResultStatus.Forbidden));
        using var db = testDb.NewContext();
        Assert.That(db.Users.Find("U001")!.accountRole, Is.EqualTo(AccountRoles.Member));
    }

    [Test]
    public void ChangeAnyRole_ReturnsNotFound_WhenUserDoesNotExist()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.ChangeAnyRole("U999", AccountRoles.Member, "U020");

        // Assert
        Assert.That(result.Status, Is.EqualTo(ResultStatus.NotFound));
    }
}

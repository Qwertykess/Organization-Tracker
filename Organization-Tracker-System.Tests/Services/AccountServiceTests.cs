using Microsoft.AspNetCore.Identity;
using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.Services;
using Organization_Tracker_System.Tests.Helpers;

namespace Organization_Tracker_System.Tests.Services;

// Emails are not really sent: FakeEmailSender records the code instead.
[TestFixture]
public class AccountServiceTests
{
    private const string SamplePassword = "Password123!";   // every sample account uses this

    private TestDb testDb = null!;
    private FakeEmailSender email = null!;

    [SetUp]
    public void SetUp()
    {
        // fresh sample data and a fresh fake email sender before every test
        testDb = new TestDb();
        email = new FakeEmailSender();
    }

    private AccountService CreateService() => new(testDb.NewContext(), email, new PasswordHasher<UserModel>());

    private ServiceResult RegisterNewPerson(string emailAddress = "new.person@email.com") =>
        CreateService().Register("New Person", emailAddress, "secret123", "secret123");

    private void SetAccount(string userId, Action<UserAccountModel> change)
    {
        using var db = testDb.NewContext();
        change(db.UserAccount.Find(userId)!);
        db.SaveChanges();
    }

    // ---------- login ----------

    [TestCase("paolo.mendoza@email.com", AccountRoles.Officer)]
    [TestCase("rafael.garcia@email.com", AccountRoles.Developer)]
    [TestCase("maria.santos@email.com", AccountRoles.Member)]
    public void Login_SucceedsWithCorrectPassword(string emailAddress, AccountRoles expectedRole)
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.Login(emailAddress, SamplePassword);

        // Assert
        Assert.That(result.Succeeded, Is.True);
        Assert.That(result.User!.accountRole, Is.EqualTo(expectedRole));
    }

    [Test]
    public void Login_IgnoresSpacesAroundTheEmail()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.Login("  maria.santos@email.com  ", SamplePassword);

        // Assert
        Assert.That(result.Succeeded, Is.True);
    }

    [TestCase("maria.santos@email.com", "WrongPassword")]
    [TestCase("maria.santos@email.com", "")]
    [TestCase("maria.santos@email.com", null)]
    [TestCase("nobody@email.com", SamplePassword)]
    [TestCase("liza.ramos@email.com", SamplePassword)]   // guest profile, no account
    [TestCase("", "")]
    public void Login_FailsWithWrongEmailOrPassword(string? emailAddress, string? password)
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.Login(emailAddress, password);

        // Assert
        Assert.That(result.Outcome, Is.EqualTo(LoginOutcome.WrongCredentials));
        Assert.That(result.Message, Is.EqualTo("Wrong email or password."));
        Assert.That(result.User, Is.Null);
    }

    [Test]
    public void Login_FailsSafely_WhenStoredPasswordIsNotARealHash()
    {
        // Arrange
        SetAccount("U001", a => a.passwordHashed = "fake-hash");

        // Act
        var result = CreateService().Login("maria.santos@email.com", "fake-hash");

        // Assert
        Assert.That(result.Outcome, Is.EqualTo(LoginOutcome.WrongCredentials));
    }

    [Test]
    public void Login_AsksToVerifyEmail_WhenNotVerified()
    {
        // Arrange
        SetAccount("U002", a => a.isEmailVerified = false);

        // Act
        var result = CreateService().Login("carlo.reyes@email.com", SamplePassword);

        // Assert
        Assert.That(result.Outcome, Is.EqualTo(LoginOutcome.EmailNotVerified));
    }

    [Test]
    public void Login_WaitsForOfficer_WhenNotAcceptedYet()
    {
        // Arrange
        SetAccount("U002", a => a.accountStatus = AccountStatus.Pending_Verification);

        // Act
        var result = CreateService().Login("carlo.reyes@email.com", SamplePassword);

        // Assert
        Assert.That(result.Outcome, Is.EqualTo(LoginOutcome.NotAccepted));
        Assert.That(result.Message, Is.EqualTo("Your account is waiting to be accepted by an officer."));
    }

    // ---------- register ----------

    [Test]
    public void Register_CreatesMemberWithNextIdAndUnverifiedAccount()
    {
        // Arrange: the highest sample member ID is U020

        // Act
        var result = RegisterNewPerson();

        // Assert
        Assert.That(result.Succeeded, Is.True);
        using var db = testDb.NewContext();
        var user = db.Users.Single(u => u.emailAddress == "new.person@email.com");
        Assert.That(user.userID, Is.EqualTo("U021"));
        Assert.That(user.accountRole, Is.EqualTo(AccountRoles.Member));

        var account = db.UserAccount.Find("U021")!;
        Assert.That(account.isEmailVerified, Is.False);
        Assert.That(account.accountStatus, Is.EqualTo(AccountStatus.Guest));
        Assert.That(account.passwordHashed, Is.Not.EqualTo("secret123"));   // stored as a hash, never plain text
    }

    [Test]
    public void Register_EmailsTheSameCodeThatIsStored()
    {
        // Arrange: nothing sent yet

        // Act
        RegisterNewPerson();

        // Assert
        Assert.That(email.Sent, Has.Count.EqualTo(1));
        var sent = email.Sent[0];
        Assert.That(sent.To, Is.EqualTo("new.person@email.com"));
        Assert.That(sent.Code, Does.Match("^[0-9]{6}$"));

        using var db = testDb.NewContext();
        var account = db.UserAccount.Find("U021")!;
        Assert.That(account.otpCode, Is.EqualTo(sent.Code));
        Assert.That(account.otpExpiry!.Value, Is.InRange(DateTime.Now.AddMinutes(9), DateTime.Now.AddMinutes(11)));
    }

    [Test]
    public void Register_ThenTheNewPasswordWorksAfterVerifyingAndAccepting()
    {
        // Arrange
        RegisterNewPerson();
        CreateService().VerifyOtp("new.person@email.com", email.LastCode);
        SetAccount("U021", a => a.accountStatus = AccountStatus.Accepted);

        // Act
        var result = CreateService().Login("new.person@email.com", "secret123");

        // Assert
        Assert.That(result.Succeeded, Is.True);
    }

    private const string NameOrEmailMessage = "Please enter a name and an email (up to 100 characters each).";

    private static readonly object?[] InvalidForms =
    [
        //              name,              email,         password,    confirm,     expected message
        new object?[] { "",                "a@email.com", "secret123", "secret123", NameOrEmailMessage },
        new object?[] { "   ",             "a@email.com", "secret123", "secret123", NameOrEmailMessage },
        new object?[] { null,              "a@email.com", "secret123", "secret123", NameOrEmailMessage },
        new object?[] { "Name",            "",            "secret123", "secret123", NameOrEmailMessage },
        new object?[] { new string('a', 101), "a@email.com", "secret123", "secret123", NameOrEmailMessage },
        new object?[] { "Name",            "a@email.com", "secret123", "secret124", "Passwords do not match." },
        new object?[] { "Name",            "a@email.com", "short",     "short",     "The password must be at least 8 characters." },
        new object?[] { "Name",            "a@email.com", null,        null,        "The password must be at least 8 characters." },
    ];

    [TestCaseSource(nameof(InvalidForms))]
    public void Register_RejectsInvalidForm_AndSendsNothing(string? name, string? emailAddress, string? password, string? confirm, string expectedMessage)
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.Register(name, emailAddress, password, confirm);

        // Assert
        Assert.That(result.Status, Is.EqualTo(ResultStatus.Invalid));
        Assert.That(result.Message, Is.EqualTo(expectedMessage));
        Assert.That(email.Sent, Is.Empty);
    }

    [TestCase("maria.santos@email.com")]     // verified member
    [TestCase("paolo.mendoza@email.com")]    // officer
    public void Register_RejectsEmailThatIsAlreadyRegistered(string emailAddress)
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.Register("Someone", emailAddress, "secret123", "secret123");

        // Assert
        Assert.That(result.Message, Is.EqualTo("This email is already registered. Please log in."));
        Assert.That(email.Sent, Is.Empty);
    }

    [Test]
    public void Register_ReusesGuestProfile_AndMakesItAMember()
    {
        // Arrange: Liza (G001) joined an event as a guest, now she registers with the same email
        var service = CreateService();

        // Act
        var result = service.Register("Liza M. Ramos", "liza.ramos@email.com", "secret123", "secret123");

        // Assert
        Assert.That(result.Succeeded, Is.True);
        using var db = testDb.NewContext();
        var liza = db.Users.Single(u => u.emailAddress == "liza.ramos@email.com");
        Assert.That(liza.userID, Is.EqualTo("G001"));   // same profile, so her event history stays
        Assert.That(liza.fullName, Is.EqualTo("Liza M. Ramos"));
        Assert.That(liza.accountRole, Is.EqualTo(AccountRoles.Member));
        Assert.That(db.UserAccount.Find("G001"), Is.Not.Null);
    }

    [Test]
    public void Register_Again_BeforeVerifying_ReusesTheSameAccount()
    {
        // Arrange
        RegisterNewPerson();

        // Act
        var result = RegisterNewPerson();

        // Assert
        Assert.That(result.Succeeded, Is.True);
        using var db = testDb.NewContext();
        Assert.That(db.Users.Count(u => u.emailAddress == "new.person@email.com"), Is.EqualTo(1));
        Assert.That(email.Sent, Has.Count.EqualTo(2));
    }

    [Test]
    public void Register_SavesAccount_EvenWhenEmailCannotBeSent()
    {
        // Arrange
        email.Fail = true;

        // Act
        var result = RegisterNewPerson();

        // Assert
        Assert.That(result.Status, Is.EqualTo(ResultStatus.Invalid));
        Assert.That(result.Message, Does.StartWith("Your account was saved but the email could not be sent"));
        using var db = testDb.NewContext();
        Assert.That(db.UserAccount.Find("U021"), Is.Not.Null);
    }

    // ---------- verify code ----------

    [Test]
    public void VerifyOtp_CorrectCode_VerifiesAndWaitsForAcceptance()
    {
        // Arrange
        RegisterNewPerson();

        // Act
        var result = CreateService().VerifyOtp("new.person@email.com", email.LastCode);

        // Assert
        Assert.That(result.Outcome, Is.EqualTo(OtpOutcome.Verified));
        using var db = testDb.NewContext();
        var account = db.UserAccount.Find("U021")!;
        Assert.That(account.isEmailVerified, Is.True);
        Assert.That(account.accountStatus, Is.EqualTo(AccountStatus.Pending_Verification));
        Assert.That(account.dateVerified, Is.EqualTo(DateOnly.FromDateTime(DateTime.Today)));
        Assert.That(account.otpCode, Is.Null);   // the code can't be used twice
    }

    [Test]
    public void VerifyOtp_IgnoresSpacesAroundTheCode()
    {
        // Arrange
        RegisterNewPerson();

        // Act
        var result = CreateService().VerifyOtp(" new.person@email.com ", " " + email.LastCode + " ");

        // Assert
        Assert.That(result.Outcome, Is.EqualTo(OtpOutcome.Verified));
    }

    [Test]
    public void VerifyOtp_WrongCode_Fails()
    {
        // Arrange
        RegisterNewPerson();
        string wrong = email.LastCode == "000000" ? "111111" : "000000";

        // Act
        var result = CreateService().VerifyOtp("new.person@email.com", wrong);

        // Assert
        Assert.That(result.Outcome, Is.EqualTo(OtpOutcome.Failed));
        Assert.That(result.Message, Is.EqualTo("Wrong code. Try again."));
    }

    [Test]
    public void VerifyOtp_ExpiredCode_Fails()
    {
        // Arrange
        RegisterNewPerson();
        SetAccount("U021", a => a.otpExpiry = DateTime.Now.AddMinutes(-1));

        // Act
        var result = CreateService().VerifyOtp("new.person@email.com", email.LastCode);

        // Assert
        Assert.That(result.Message, Is.EqualTo("The code has expired. Click Resend code."));
    }

    [Test]
    public void VerifyOtp_AlreadyVerified_SendsToLogin()
    {
        // Arrange: Maria is already verified
        var service = CreateService();

        // Act
        var result = service.VerifyOtp("maria.santos@email.com", "123456");

        // Assert
        Assert.That(result.Outcome, Is.EqualTo(OtpOutcome.AlreadyVerified));
    }

    [Test]
    public void VerifyOtp_UnknownEmail_Fails()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.VerifyOtp("nobody@email.com", "123456");

        // Assert
        Assert.That(result.Outcome, Is.EqualTo(OtpOutcome.Failed));
        Assert.That(result.Message, Is.EqualTo("No user found for the email: [nobody@email.com]"));
    }

    // ---------- resend code ----------

    [Test]
    public void ResendOtp_SendsANewCode_AndOnlyTheNewOneWorks()
    {
        // Arrange
        RegisterNewPerson();
        string oldCode = email.LastCode;

        // Act
        var result = CreateService().ResendOtp("new.person@email.com");

        // Assert
        Assert.That(result.Succeeded, Is.True);
        Assert.That(email.Sent, Has.Count.EqualTo(2));
        using (var db = testDb.NewContext())
        {
            Assert.That(db.UserAccount.Find("U021")!.otpCode, Is.EqualTo(email.LastCode));
        }

        if (oldCode != email.LastCode)   // a random code can (rarely) be the same twice
            Assert.That(CreateService().VerifyOtp("new.person@email.com", oldCode).Outcome, Is.EqualTo(OtpOutcome.Failed));
        Assert.That(CreateService().VerifyOtp("new.person@email.com", email.LastCode).Outcome, Is.EqualTo(OtpOutcome.Verified));
    }

    [TestCase("maria.santos@email.com")]   // already verified
    [TestCase("nobody@email.com")]         // no such account
    public void ResendOtp_NothingToResend(string emailAddress)
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.ResendOtp(emailAddress);

        // Assert
        Assert.That(result.Status, Is.EqualTo(ResultStatus.NotFound));
        Assert.That(email.Sent, Is.Empty);
    }

    [Test]
    public void ResendOtp_ReportsWhenEmailCannotBeSent()
    {
        // Arrange
        RegisterNewPerson();
        email.Fail = true;

        // Act
        var result = CreateService().ResendOtp("new.person@email.com");

        // Assert
        Assert.That(result.Message, Is.EqualTo("The email could not be sent. Check the email settings."));
    }

    // ---------- user IDs ----------

    [TestCase(new string[0], "U001")]
    [TestCase(new[] { "U001", "U020", "G001" }, "U021")]   // guest IDs are ignored
    [TestCase(new[] { "U009", "U010" }, "U011")]
    public void NextUserId_ReturnsHighestPlusOne(string[] existing, string expected)
    {
        // Arrange: the existing IDs come from the test case

        // Act
        var next = AccountService.NextUserId(existing);

        // Assert
        Assert.That(next, Is.EqualTo(expected));
    }
}

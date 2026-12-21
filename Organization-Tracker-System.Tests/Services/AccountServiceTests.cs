using Microsoft.AspNetCore.Identity;
using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.Services;
using Organization_Tracker_System.Tests.Helpers;

namespace Organization_Tracker_System.Tests.Services;

// Emails are not really sent: FakeEmailSender records the code instead.
public class AccountServiceTests
{
    private const string SamplePassword = "Password123!";   // every sample account uses this

    private readonly TestDb testDb = new();
    private readonly FakeEmailSender email = new();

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

    [Theory]
    [InlineData("paolo.mendoza@email.com", AccountRoles.Officer)]
    [InlineData("rafael.garcia@email.com", AccountRoles.Developer)]
    [InlineData("maria.santos@email.com", AccountRoles.Member)]
    public void Login_SucceedsWithCorrectPassword(string emailAddress, AccountRoles expectedRole)
    {
        var result = CreateService().Login(emailAddress, SamplePassword);

        Assert.True(result.Succeeded);
        Assert.Equal(expectedRole, result.User!.accountRole);
    }

    [Fact]
    public void Login_IgnoresSpacesAroundTheEmail()
    {
        Assert.True(CreateService().Login("  maria.santos@email.com  ", SamplePassword).Succeeded);
    }

    [Theory]
    [InlineData("maria.santos@email.com", "WrongPassword")]
    [InlineData("maria.santos@email.com", "")]
    [InlineData("maria.santos@email.com", null)]
    [InlineData("nobody@email.com", SamplePassword)]
    [InlineData("liza.ramos@email.com", SamplePassword)]   // guest profile, no account
    [InlineData("", "")]
    public void Login_FailsWithWrongEmailOrPassword(string? emailAddress, string? password)
    {
        var result = CreateService().Login(emailAddress, password);

        Assert.Equal(LoginOutcome.WrongCredentials, result.Outcome);
        Assert.Equal("Wrong email or password.", result.Message);
        Assert.Null(result.User);
    }

    [Fact]
    public void Login_FailsSafely_WhenStoredPasswordIsNotARealHash()
    {
        SetAccount("U001", a => a.passwordHashed = "fake-hash");

        Assert.Equal(LoginOutcome.WrongCredentials, CreateService().Login("maria.santos@email.com", "fake-hash").Outcome);
    }

    [Fact]
    public void Login_AsksToVerifyEmail_WhenNotVerified()
    {
        SetAccount("U002", a => a.isEmailVerified = false);

        var result = CreateService().Login("carlo.reyes@email.com", SamplePassword);

        Assert.Equal(LoginOutcome.EmailNotVerified, result.Outcome);
    }

    [Fact]
    public void Login_WaitsForOfficer_WhenNotAcceptedYet()
    {
        SetAccount("U002", a => a.accountStatus = AccountStatus.Pending_Verification);

        var result = CreateService().Login("carlo.reyes@email.com", SamplePassword);

        Assert.Equal(LoginOutcome.NotAccepted, result.Outcome);
        Assert.Equal("Your account is waiting to be accepted by an officer.", result.Message);
    }

    // ---------- register ----------

    [Fact]
    public void Register_CreatesMemberWithNextIdAndUnverifiedAccount()
    {
        var result = RegisterNewPerson();

        Assert.True(result.Succeeded);
        using var db = testDb.NewContext();
        var user = db.Users.Single(u => u.emailAddress == "new.person@email.com");
        Assert.Equal("U021", user.userID);   // highest sample ID is U020
        Assert.Equal(AccountRoles.Member, user.accountRole);

        var account = db.UserAccount.Find("U021")!;
        Assert.False(account.isEmailVerified);
        Assert.Equal(AccountStatus.Guest, account.accountStatus);
        Assert.NotEqual("secret123", account.passwordHashed);   // stored as a hash, never plain text
    }

    [Fact]
    public void Register_EmailsTheSameCodeThatIsStored()
    {
        RegisterNewPerson();

        var sent = Assert.Single(email.Sent);
        Assert.Equal("new.person@email.com", sent.To);
        Assert.Matches("^[0-9]{6}$", sent.Code);

        using var db = testDb.NewContext();
        var account = db.UserAccount.Find("U021")!;
        Assert.Equal(sent.Code, account.otpCode);
        Assert.InRange(account.otpExpiry!.Value, DateTime.Now.AddMinutes(9), DateTime.Now.AddMinutes(11));
    }

    [Fact]
    public void Register_ThenTheNewPasswordWorksAfterVerifyingAndAccepting()
    {
        RegisterNewPerson();
        CreateService().VerifyOtp("new.person@email.com", email.LastCode);
        SetAccount("U021", a => a.accountStatus = AccountStatus.Accepted);

        Assert.True(CreateService().Login("new.person@email.com", "secret123").Succeeded);
    }

    public static TheoryData<string?, string?, string?, string?, string> InvalidForms => new()
    {
        { "",             "a@email.com", "secret123", "secret123", "Please enter a name and an email (up to 100 characters each)." },
        { "   ",          "a@email.com", "secret123", "secret123", "Please enter a name and an email (up to 100 characters each)." },
        { null,           "a@email.com", "secret123", "secret123", "Please enter a name and an email (up to 100 characters each)." },
        { "Name",         "",            "secret123", "secret123", "Please enter a name and an email (up to 100 characters each)." },
        { new('a', 101),  "a@email.com", "secret123", "secret123", "Please enter a name and an email (up to 100 characters each)." },
        { "Name",         "a@email.com", "secret123", "secret124", "Passwords do not match." },
        { "Name",         "a@email.com", "short",     "short",     "The password must be at least 8 characters." },
        { "Name",         "a@email.com", null,        null,        "The password must be at least 8 characters." },
    };

    [Theory]
    [MemberData(nameof(InvalidForms))]
    public void Register_RejectsInvalidForm_AndSendsNothing(string? name, string? emailAddress, string? password, string? confirm, string expectedMessage)
    {
        var result = CreateService().Register(name, emailAddress, password, confirm);

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Equal(expectedMessage, result.Message);
        Assert.Empty(email.Sent);
    }

    [Theory]
    [InlineData("maria.santos@email.com")]     // verified member
    [InlineData("paolo.mendoza@email.com")]    // officer
    public void Register_RejectsEmailThatIsAlreadyRegistered(string emailAddress)
    {
        var result = CreateService().Register("Someone", emailAddress, "secret123", "secret123");

        Assert.Equal("This email is already registered. Please log in.", result.Message);
        Assert.Empty(email.Sent);
    }

    [Fact]
    public void Register_ReusesGuestProfile_AndMakesItAMember()
    {
        // Liza (G001) joined an event as a guest, now she registers with the same email
        var result = CreateService().Register("Liza M. Ramos", "liza.ramos@email.com", "secret123", "secret123");

        Assert.True(result.Succeeded);
        using var db = testDb.NewContext();
        var liza = db.Users.Single(u => u.emailAddress == "liza.ramos@email.com");
        Assert.Equal("G001", liza.userID);   // same profile, so her event history stays
        Assert.Equal("Liza M. Ramos", liza.fullName);
        Assert.Equal(AccountRoles.Member, liza.accountRole);
        Assert.NotNull(db.UserAccount.Find("G001"));
    }

    [Fact]
    public void Register_Again_BeforeVerifying_ReusesTheSameAccount()
    {
        RegisterNewPerson();
        var result = RegisterNewPerson();

        Assert.True(result.Succeeded);
        using var db = testDb.NewContext();
        Assert.Single(db.Users.Where(u => u.emailAddress == "new.person@email.com"));
        Assert.Equal(2, email.Sent.Count);
    }

    [Fact]
    public void Register_SavesAccount_EvenWhenEmailCannotBeSent()
    {
        email.Fail = true;

        var result = RegisterNewPerson();

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.StartsWith("Your account was saved but the email could not be sent", result.Message);
        using var db = testDb.NewContext();
        Assert.NotNull(db.UserAccount.Find("U021"));
    }

    // ---------- verify code ----------

    [Fact]
    public void VerifyOtp_CorrectCode_VerifiesAndWaitsForAcceptance()
    {
        RegisterNewPerson();

        var result = CreateService().VerifyOtp("new.person@email.com", email.LastCode);

        Assert.Equal(OtpOutcome.Verified, result.Outcome);
        using var db = testDb.NewContext();
        var account = db.UserAccount.Find("U021")!;
        Assert.True(account.isEmailVerified);
        Assert.Equal(AccountStatus.Pending_Verification, account.accountStatus);
        Assert.Equal(DateOnly.FromDateTime(DateTime.Today), account.dateVerified);
        Assert.Null(account.otpCode);   // the code can't be used twice
    }

    [Fact]
    public void VerifyOtp_IgnoresSpacesAroundTheCode()
    {
        RegisterNewPerson();

        var result = CreateService().VerifyOtp(" new.person@email.com ", " " + email.LastCode + " ");

        Assert.Equal(OtpOutcome.Verified, result.Outcome);
    }

    [Fact]
    public void VerifyOtp_WrongCode_Fails()
    {
        RegisterNewPerson();
        string wrong = email.LastCode == "000000" ? "111111" : "000000";

        var result = CreateService().VerifyOtp("new.person@email.com", wrong);

        Assert.Equal(OtpOutcome.Failed, result.Outcome);
        Assert.Equal("Wrong code. Try again.", result.Message);
    }

    [Fact]
    public void VerifyOtp_ExpiredCode_Fails()
    {
        RegisterNewPerson();
        SetAccount("U021", a => a.otpExpiry = DateTime.Now.AddMinutes(-1));

        var result = CreateService().VerifyOtp("new.person@email.com", email.LastCode);

        Assert.Equal("The code has expired. Click Resend code.", result.Message);
    }

    [Fact]
    public void VerifyOtp_AlreadyVerified_SendsToLogin()
    {
        var result = CreateService().VerifyOtp("maria.santos@email.com", "123456");

        Assert.Equal(OtpOutcome.AlreadyVerified, result.Outcome);
    }

    [Fact]
    public void VerifyOtp_UnknownEmail_Fails()
    {
        var result = CreateService().VerifyOtp("nobody@email.com", "123456");

        Assert.Equal(OtpOutcome.Failed, result.Outcome);
        Assert.Equal("No user found for the email: [nobody@email.com]", result.Message);
    }

    // ---------- resend code ----------

    [Fact]
    public void ResendOtp_SendsANewCode_AndOnlyTheNewOneWorks()
    {
        RegisterNewPerson();
        string oldCode = email.LastCode;

        var result = CreateService().ResendOtp("new.person@email.com");

        Assert.True(result.Succeeded);
        Assert.Equal(2, email.Sent.Count);
        using (var db = testDb.NewContext())
        {
            Assert.Equal(email.LastCode, db.UserAccount.Find("U021")!.otpCode);
        }

        if (oldCode != email.LastCode)   // a random code can (rarely) be the same twice
            Assert.Equal(OtpOutcome.Failed, CreateService().VerifyOtp("new.person@email.com", oldCode).Outcome);
        Assert.Equal(OtpOutcome.Verified, CreateService().VerifyOtp("new.person@email.com", email.LastCode).Outcome);
    }

    [Theory]
    [InlineData("maria.santos@email.com")]   // already verified
    [InlineData("nobody@email.com")]         // no such account
    public void ResendOtp_NothingToResend(string emailAddress)
    {
        var result = CreateService().ResendOtp(emailAddress);

        Assert.Equal(ResultStatus.NotFound, result.Status);
        Assert.Empty(email.Sent);
    }

    [Fact]
    public void ResendOtp_ReportsWhenEmailCannotBeSent()
    {
        RegisterNewPerson();
        email.Fail = true;

        var result = CreateService().ResendOtp("new.person@email.com");

        Assert.Equal("The email could not be sent. Check the email settings.", result.Message);
    }

    // ---------- user IDs ----------

    [Theory]
    [InlineData(new string[0], "U001")]
    [InlineData(new[] { "U001", "U020", "G001" }, "U021")]   // guest IDs are ignored
    [InlineData(new[] { "U009", "U010" }, "U011")]
    public void NextUserId_ReturnsHighestPlusOne(string[] existing, string expected)
    {
        Assert.Equal(expected, AccountService.NextUserId(existing));
    }
}

using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;

namespace Organization_Tracker_System.Services;

public class AccountService(
    SystemDbContext db,
    IEmailSender emailSender,
    IPasswordHasher<UserModel> passwordHasher) : IAccountService
{
    private const int OtpMinutes = 10;

    // ---------- login ----------

    public LoginResult Login(string? email, string? password)
    {
        var (user, account) = FindByEmail(email);

        if (user == null || account == null || !PasswordIsCorrect(user, account, password))
            return new LoginResult(LoginOutcome.WrongCredentials, "Wrong email or password.");

        if (!account.isEmailVerified)
            return new LoginResult(LoginOutcome.EmailNotVerified, "Please verify your email first. Enter the code we sent you.");

        if (account.accountStatus != AccountStatus.Accepted)
            return new LoginResult(LoginOutcome.NotAccepted, "Your account is waiting to be accepted by an officer.");

        return new LoginResult(LoginOutcome.Success, "", user);
    }

    // ---------- register ----------

    public ServiceResult Register(string? fullName, string? email, string? password, string? confirmPassword)
    {
        fullName = (fullName ?? "").Trim();
        email = (email ?? "").Trim();

        var error = ValidateRegistration(fullName, email, password, confirmPassword);
        if (error != null) return ServiceResult.Invalid(error);

        var (user, account) = FindByEmail(email);

        if (user != null)
        {
            // already registered and verified, or an officer/developer/member profile without an account
            if ((account != null && account.isEmailVerified) ||
                (account == null && user.accountRole != AccountRoles.Guest))
            {
                return ServiceResult.Invalid("This email is already registered. Please log in.");
            }

            // an old guest profile or an unverified account: reuse it
            user.fullName = fullName;
            user.accountRole = AccountRoles.Member;
        }
        else
        {
            user = new UserModel
            {
                userID = NextUserId(db.Users.Select(u => u.userID).ToList()),
                fullName = fullName,
                emailAddress = email,
                accountRole = AccountRoles.Member
            };
            db.Users.Add(user);
        }

        if (account == null)
        {
            account = new UserAccountModel { userID = user.userID };
            db.UserAccount.Add(account);
        }

        string code = NewOtp();

        account.passwordHashed = passwordHasher.HashPassword(user, password!);
        account.isEmailVerified = false;
        account.accountStatus = AccountStatus.Guest;
        account.otpCode = code;
        account.otpExpiry = DateTime.Now.AddMinutes(OtpMinutes);
        db.SaveChanges();

        if (!TrySendOtp(email, code))
        {
            return ServiceResult.Invalid("Your account was saved but the email could not be sent. Check the email settings, then register again with the same email.");
        }

        return ServiceResult.Ok("A code was sent to your email.");
    }

    // returns an error message, or null if the form is fine
    public static string? ValidateRegistration(string fullName, string email, string? password, string? confirmPassword)
    {
        if (fullName == "" || fullName.Length > 100 || email == "" || email.Length > 100)
            return "Please enter a name and an email (up to 100 characters each).";

        if (password != confirmPassword)
            return "Passwords do not match.";

        if (password == null || password.Length < 8)
            return "The password must be at least 8 characters.";

        return null;
    }

    // ---------- email verification ----------

    public OtpResult VerifyOtp(string? email, string? otp)
    {
        email = (email ?? "").Trim();
        var (user, account) = FindByEmail(email);

        if (user == null)
            return new OtpResult(OtpOutcome.Failed, "No user found for the email: [" + email + "]");

        if (account == null)
            return new OtpResult(OtpOutcome.Failed, "The user " + user.userID + " has no account row.");

        if (account.isEmailVerified)
            return new OtpResult(OtpOutcome.AlreadyVerified, "This email is already verified. Please log in.");

        if (account.otpCode == null || account.otpExpiry == null || account.otpExpiry < DateTime.Now)
            return new OtpResult(OtpOutcome.Failed, "The code has expired. Click Resend code.");

        if (account.otpCode != (otp ?? "").Trim())
            return new OtpResult(OtpOutcome.Failed, "Wrong code. Try again.");

        account.isEmailVerified = true;
        account.dateVerified = DateOnly.FromDateTime(DateTime.Today);
        account.accountStatus = AccountStatus.Pending_Verification;
        account.otpCode = null;
        account.otpExpiry = null;
        db.SaveChanges();

        return new OtpResult(OtpOutcome.Verified, "Email verified! An officer or developer will review and accept your account.");
    }

    public ServiceResult ResendOtp(string? email)
    {
        email = (email ?? "").Trim();
        var (_, account) = FindByEmail(email);

        if (account == null || account.isEmailVerified)
            return ServiceResult.NotFound("Nothing to resend for this email.");

        string code = NewOtp();
        account.otpCode = code;
        account.otpExpiry = DateTime.Now.AddMinutes(OtpMinutes);
        db.SaveChanges();

        return TrySendOtp(email, code)
            ? ServiceResult.Ok("A new code was sent.")
            : ServiceResult.Invalid("The email could not be sent. Check the email settings.");
    }

    // ---------- helpers ----------

    // U001, U002, ... (guest IDs like G001 are ignored)
    public static string NextUserId(IEnumerable<string> existingIds)
    {
        int highest = 0;

        foreach (var id in existingIds)
        {
            if (id.StartsWith("U") && int.TryParse(id.Substring(1), out int number) && number > highest)
            {
                highest = number;
            }
        }

        return "U" + (highest + 1).ToString("000");
    }

    private (UserModel? user, UserAccountModel? account) FindByEmail(string? email)
    {
        email = (email ?? "").Trim();
        var user = db.Users.FirstOrDefault(u => u.emailAddress == email);
        var account = user == null ? null : db.UserAccount.Find(user.userID);
        return (user, account);
    }

    private bool PasswordIsCorrect(UserModel user, UserAccountModel account, string? password)
    {
        if (string.IsNullOrEmpty(account.passwordHashed) || string.IsNullOrEmpty(password)) return false;

        try
        {
            var result = passwordHasher.VerifyHashedPassword(user, account.passwordHashed, password);
            return result != PasswordVerificationResult.Failed;
        }
        catch (Exception)
        {
            return false;   // the stored value is not a real hash
        }
    }

    private bool TrySendOtp(string email, string code)
    {
        try
        {
            emailSender.SendOtp(email, code);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static string NewOtp() => RandomNumberGenerator.GetInt32(0, 1000000).ToString("000000");
}

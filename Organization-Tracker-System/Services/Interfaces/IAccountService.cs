using Organization_Tracker_System.Models;

namespace Organization_Tracker_System.Services;

public enum LoginOutcome
{
    Success, WrongCredentials, EmailNotVerified, NotAccepted
}

public record LoginResult(LoginOutcome Outcome, string Message, UserModel? User = null)
{
    public bool Succeeded => Outcome == LoginOutcome.Success;
}

public enum OtpOutcome
{
    Verified, AlreadyVerified, Failed
}

public record OtpResult(OtpOutcome Outcome, string Message);

// Logging in, registering and verifying the email with a 6-digit code.
public interface IAccountService
{
    LoginResult Login(string? email, string? password);

    ServiceResult Register(string? fullName, string? email, string? password, string? confirmPassword);
    OtpResult VerifyOtp(string? email, string? otp);
    ServiceResult ResendOtp(string? email);
}

namespace Organization_Tracker_System.Services;

// Sends emails (the 6-digit verification code).
public interface IEmailSender
{
    void SendOtp(string toEmail, string code);
}

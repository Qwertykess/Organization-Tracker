using System.Net;
using System.Net.Mail;

namespace Organization_Tracker_System.Services;

public class EmailSender(IConfiguration config) : IEmailSender
{
    public void SendOtp(string toEmail, string code)
    {
        var from = config["Email:Address"];
        var appPassword = config["Email:AppPassword"];

        if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(appPassword))
        {
            throw new InvalidOperationException("Email:Address and Email:AppPassword are not set.");
        }

        using var client = new SmtpClient("smtp.gmail.com", 587)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(from, appPassword)
        };

        var message = new MailMessage(from, toEmail,
            "Your OrgSync verification code",
            "Your verification code is " + code + ". It expires in 10 minutes.");

        client.Send(message);
    }
}
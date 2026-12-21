using Organization_Tracker_System.Services;

namespace Organization_Tracker_System.Tests.Helpers;

// Pretends to read an image: returns Text, or throws if Fail is true.
public class FakeOcrReader : IOcrReader
{
    public string Text { get; set; } = "";
    public bool Fail { get; set; }
    public int Calls { get; private set; }

    public Task<string> ReadText(byte[] imageBytes)
    {
        Calls++;
        if (Fail) throw new InvalidOperationException("cannot decode image");
        return Task.FromResult(Text);
    }
}

// Remembers the codes it was asked to send instead of sending real emails.
public class FakeEmailSender : IEmailSender
{
    public List<(string To, string Code)> Sent { get; } = new();
    public bool Fail { get; set; }

    public string LastCode => Sent[^1].Code;

    public void SendOtp(string toEmail, string code)
    {
        if (Fail) throw new InvalidOperationException("SMTP is down");
        Sent.Add((toEmail, code));
    }
}

// Keeps "saved" images in memory instead of writing files.
public class FakeIdImageStore : IIdImageStore
{
    public Dictionary<string, byte[]> Saved { get; } = new();

    public Task SaveAsync(string fileName, byte[] image)
    {
        Saved[fileName] = image;
        return Task.CompletedTask;
    }
}

using Organization_Tracker_System.Models;

namespace Organization_Tracker_System.Services;

public class IdScanService(
    IEventService events,
    IAttendanceService attendance,
    IOcrReader ocr,
    IIdImageStore imageStore) : IIdScanService
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png"];

    public async Task<ScanResult> ScanAsync(string eventId, byte[] image, string fileName, string? officerId)
    {
        // 1. check that a .jpg or .png was chosen
        string ext = Path.GetExtension(fileName).ToLower();
        if (!AllowedExtensions.Contains(ext))
            return new ScanResult(false, "Please choose a .jpg or .png image.");

        // 2. read the text from the image
        string text;
        try
        {
            text = (await ocr.ReadText(image)).ToUpper();
        }
        catch (Exception)
        {
            return new ScanResult(false, "Could not read the image. Try a clearer .jpg photo.");
        }

        // 3. find the registered people whose name appears in the text
        var matches = FindMatches(text, events.GetRegisteredUsers(eventId));

        if (matches.Count == 0)
            return new ScanResult(false, "No registered person of this event matches the name on the ID.", text);

        if (matches.Count > 1)
            return new ScanResult(false, "More than one person matches. Record the attendance manually.", text);

        var person = matches[0];

        // 4. save the image, then mark the person as present
        string savedName = eventId + "_" + person.userID + "_" + DateTime.Now.ToString("yyyyMMddHHmmss") + ext;
        await imageStore.SaveAsync(savedName, image);

        attendance.RecordScannedAttendance(eventId, person.userID, savedName, person.fullName.ToUpper(), officerId);

        return new ScanResult(true, person.fullName + " was recorded as Present.", text);
    }

    // a person matches when every word of their name appears in the text (text is upper case)
    public static List<UserModel> FindMatches(string text, IEnumerable<UserModel> users)
    {
        return users
            .Where(u => u.fullName.ToUpper().Split(' ').All(word => word == "" || text.Contains(word)))
            .ToList();
    }
}

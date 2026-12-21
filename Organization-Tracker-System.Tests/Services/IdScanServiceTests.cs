using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.Services;
using Organization_Tracker_System.Tests.Helpers;

namespace Organization_Tracker_System.Tests.Services;

// The OCR reader and image storage are fakes, so no real images or files are needed.
public class IdScanServiceTests
{
    private readonly TestDb testDb = new();
    private readonly FakeOcrReader ocr = new();
    private readonly FakeIdImageStore imageStore = new();
    private static readonly byte[] AnyImage = [1, 2, 3];

    private IdScanService CreateService()
    {
        var db = testDb.NewContext();
        return new IdScanService(new EventService(db), new AttendanceService(db), ocr, imageStore);
    }

    [Fact]
    public async Task Scan_OneMatchingName_MarksThatPersonPresent()
    {
        ocr.Text = "REPUBLIC OF THE PHILIPPINES\nSTUDENT ID\nANGELA CRUZ\n2026-0001";

        var result = await CreateService().ScanAsync("E001", AnyImage, "id.jpg", "U010");

        Assert.True(result.Success);
        Assert.Equal("Angela Cruz was recorded as Present.", result.Message);

        using var db = testDb.NewContext();
        var a = db.Attendance.Find("U003", "E001")!;
        Assert.Equal(AttendanceStatus.Present, a.attendanceStatus);   // was Absent before
        Assert.Equal("U010", a.recordedBy);
        Assert.StartsWith("E001_U003_", a.imageFileID);
        Assert.EndsWith(".jpg", a.imageFileID);
        Assert.Equal("ANGELA CRUZ", db.IDUploads.Find(a.imageFileID!)!.detectedNameByOCR);
    }

    [Fact]
    public async Task Scan_SavesTheImage()
    {
        ocr.Text = "ANGELA CRUZ";

        await CreateService().ScanAsync("E001", AnyImage, "id.png", "U010");

        var saved = Assert.Single(imageStore.Saved);
        Assert.StartsWith("E001_U003_", saved.Key);
        Assert.Equal(AnyImage, saved.Value);
    }

    [Fact]
    public async Task Scan_IgnoresUpperOrLowerCaseInTheOcrText()
    {
        ocr.Text = "angela cruz";

        var result = await CreateService().ScanAsync("E001", AnyImage, "id.jpg", "U010");

        Assert.True(result.Success);
        Assert.Equal("ANGELA CRUZ", result.DetectedText);
    }

    [Fact]
    public async Task Scan_NoMatchingName_SavesNothing()
    {
        ocr.Text = "JUAN DELA CRUZ";

        var result = await CreateService().ScanAsync("E001", AnyImage, "id.jpg", "U010");

        Assert.False(result.Success);
        Assert.Equal("No registered person of this event matches the name on the ID.", result.Message);
        Assert.Equal("JUAN DELA CRUZ", result.DetectedText);
        Assert.Empty(imageStore.Saved);
    }

    [Fact]
    public async Task Scan_PersonNotRegisteredForThisEvent_DoesNotMatch()
    {
        // Carlo is registered for E001 but not for E002
        ocr.Text = "CARLO REYES";

        var result = await CreateService().ScanAsync("E002", AnyImage, "id.jpg", "U010");

        Assert.False(result.Success);
    }

    [Fact]
    public async Task Scan_MoreThanOneMatch_AsksForManualRecording()
    {
        ocr.Text = "MARIA SANTOS / CARLO REYES";

        var result = await CreateService().ScanAsync("E001", AnyImage, "id.jpg", "U010");

        Assert.False(result.Success);
        Assert.Equal("More than one person matches. Record the attendance manually.", result.Message);
        Assert.Empty(imageStore.Saved);
    }

    [Theory]
    [InlineData("id.txt")]
    [InlineData("id.pdf")]
    [InlineData("id.gif")]
    [InlineData("id")]
    public async Task Scan_RejectsFilesThatAreNotJpgOrPng_WithoutRunningOcr(string fileName)
    {
        var result = await CreateService().ScanAsync("E001", AnyImage, fileName, "U010");

        Assert.False(result.Success);
        Assert.Equal("Please choose a .jpg or .png image.", result.Message);
        Assert.Equal(0, ocr.Calls);
    }

    [Theory]
    [InlineData("id.jpg")]
    [InlineData("id.JPEG")]
    [InlineData("id.Png")]
    public async Task Scan_AcceptsJpgAndPngInAnyCase(string fileName)
    {
        ocr.Text = "ANGELA CRUZ";

        var result = await CreateService().ScanAsync("E001", AnyImage, fileName, "U010");

        Assert.True(result.Success);
    }

    [Fact]
    public async Task Scan_OcrFails_ShowsCouldNotRead()
    {
        ocr.Fail = true;

        var result = await CreateService().ScanAsync("E001", AnyImage, "id.jpg", "U010");

        Assert.False(result.Success);
        Assert.Equal("Could not read the image. Try a clearer .jpg photo.", result.Message);
        Assert.Null(result.DetectedText);
    }

    // ---------- name matching ----------

    private static readonly List<UserModel> People =
    [
        new() { userID = "U001", fullName = "Maria Santos" },
        new() { userID = "U002", fullName = "Carlo Reyes" },
    ];

    [Theory]
    [InlineData("MARIA SANTOS", "U001")]
    [InlineData("SANTOS, MARIA", "U001")]                // word order doesn't matter
    [InlineData("NAME: MARIA L. SANTOS", "U001")]        // extra words are fine
    [InlineData("CARLO REYES 2026-0002", "U002")]
    public void FindMatches_MatchesWhenEveryWordOfTheNameIsInTheText(string text, string expectedId)
    {
        var match = Assert.Single(IdScanService.FindMatches(text, People));
        Assert.Equal(expectedId, match.userID);
    }

    [Theory]
    [InlineData("MARIA")]                // only the first name
    [InlineData("SANTOS")]               // only the last name
    [InlineData("")]
    public void FindMatches_NeedsTheWholeName(string text)
    {
        Assert.Empty(IdScanService.FindMatches(text, People));
    }
}

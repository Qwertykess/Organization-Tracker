using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.Services;
using Organization_Tracker_System.Tests.Helpers;

namespace Organization_Tracker_System.Tests.Services;

// The OCR reader and image storage are fakes, so no real images or files are needed.
[TestFixture]
public class IdScanServiceTests
{
    private TestDb testDb = null!;
    private FakeOcrReader ocr = null!;
    private FakeIdImageStore imageStore = null!;
    private static readonly byte[] AnyImage = [1, 2, 3];

    [SetUp]
    public void SetUp()
    {
        // fresh sample data and fresh fakes before every test
        testDb = new TestDb();
        ocr = new FakeOcrReader();
        imageStore = new FakeIdImageStore();
    }

    private IdScanService CreateService()
    {
        var db = testDb.NewContext();
        return new IdScanService(new EventService(db), new AttendanceService(db), ocr, imageStore);
    }

    [Test]
    public async Task Scan_OneMatchingName_MarksThatPersonPresent()
    {
        // Arrange: Angela (U003) is marked Absent for E001 in the sample data
        ocr.Text = "REPUBLIC OF THE PHILIPPINES\nSTUDENT ID\nANGELA CRUZ\n2026-0001";

        // Act
        var result = await CreateService().ScanAsync("E001", AnyImage, "id.jpg", "U010");

        // Assert
        Assert.That(result.Success, Is.True);
        Assert.That(result.Message, Is.EqualTo("Angela Cruz was recorded as Present."));

        using var db = testDb.NewContext();
        var a = db.Attendance.Find("U003", "E001")!;
        Assert.That(a.attendanceStatus, Is.EqualTo(AttendanceStatus.Present));
        Assert.That(a.recordedBy, Is.EqualTo("U010"));
        Assert.That(a.imageFileID, Does.StartWith("E001_U003_"));
        Assert.That(a.imageFileID, Does.EndWith(".jpg"));
        Assert.That(db.IDUploads.Find(a.imageFileID!)!.detectedNameByOCR, Is.EqualTo("ANGELA CRUZ"));
    }

    [Test]
    public async Task Scan_SavesTheImage()
    {
        // Arrange
        ocr.Text = "ANGELA CRUZ";

        // Act
        await CreateService().ScanAsync("E001", AnyImage, "id.png", "U010");

        // Assert
        Assert.That(imageStore.Saved, Has.Count.EqualTo(1));
        var saved = imageStore.Saved.Single();
        Assert.That(saved.Key, Does.StartWith("E001_U003_"));
        Assert.That(saved.Value, Is.EqualTo(AnyImage));
    }

    [Test]
    public async Task Scan_IgnoresUpperOrLowerCaseInTheOcrText()
    {
        // Arrange
        ocr.Text = "angela cruz";

        // Act
        var result = await CreateService().ScanAsync("E001", AnyImage, "id.jpg", "U010");

        // Assert
        Assert.That(result.Success, Is.True);
        Assert.That(result.DetectedText, Is.EqualTo("ANGELA CRUZ"));
    }

    [Test]
    public async Task Scan_NoMatchingName_SavesNothing()
    {
        // Arrange
        ocr.Text = "JUAN DELA CRUZ";

        // Act
        var result = await CreateService().ScanAsync("E001", AnyImage, "id.jpg", "U010");

        // Assert
        Assert.That(result.Success, Is.False);
        Assert.That(result.Message, Is.EqualTo("No registered person of this event matches the name on the ID."));
        Assert.That(result.DetectedText, Is.EqualTo("JUAN DELA CRUZ"));
        Assert.That(imageStore.Saved, Is.Empty);
    }

    [Test]
    public async Task Scan_PersonNotRegisteredForThisEvent_DoesNotMatch()
    {
        // Arrange: Carlo is registered for E001 but not for E002
        ocr.Text = "CARLO REYES";

        // Act
        var result = await CreateService().ScanAsync("E002", AnyImage, "id.jpg", "U010");

        // Assert
        Assert.That(result.Success, Is.False);
    }

    [Test]
    public async Task Scan_MoreThanOneMatch_AsksForManualRecording()
    {
        // Arrange
        ocr.Text = "MARIA SANTOS / CARLO REYES";

        // Act
        var result = await CreateService().ScanAsync("E001", AnyImage, "id.jpg", "U010");

        // Assert
        Assert.That(result.Success, Is.False);
        Assert.That(result.Message, Is.EqualTo("More than one person matches. Record the attendance manually."));
        Assert.That(imageStore.Saved, Is.Empty);
    }

    [TestCase("id.txt")]
    [TestCase("id.pdf")]
    [TestCase("id.gif")]
    [TestCase("id")]
    public async Task Scan_RejectsFilesThatAreNotJpgOrPng_WithoutRunningOcr(string fileName)
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = await service.ScanAsync("E001", AnyImage, fileName, "U010");

        // Assert
        Assert.That(result.Success, Is.False);
        Assert.That(result.Message, Is.EqualTo("Please choose a .jpg or .png image."));
        Assert.That(ocr.Calls, Is.EqualTo(0));
    }

    [TestCase("id.jpg")]
    [TestCase("id.JPEG")]
    [TestCase("id.Png")]
    public async Task Scan_AcceptsJpgAndPngInAnyCase(string fileName)
    {
        // Arrange
        ocr.Text = "ANGELA CRUZ";

        // Act
        var result = await CreateService().ScanAsync("E001", AnyImage, fileName, "U010");

        // Assert
        Assert.That(result.Success, Is.True);
    }

    [Test]
    public async Task Scan_OcrFails_ShowsCouldNotRead()
    {
        // Arrange
        ocr.Fail = true;

        // Act
        var result = await CreateService().ScanAsync("E001", AnyImage, "id.jpg", "U010");

        // Assert
        Assert.That(result.Success, Is.False);
        Assert.That(result.Message, Is.EqualTo("Could not read the image. Try a clearer .jpg photo."));
        Assert.That(result.DetectedText, Is.Null);
    }

    // ---------- name matching ----------

    private static readonly List<UserModel> People =
    [
        new() { userID = "U001", fullName = "Maria Santos" },
        new() { userID = "U002", fullName = "Carlo Reyes" },
    ];

    [TestCase("MARIA SANTOS", "U001")]
    [TestCase("SANTOS, MARIA", "U001")]                // word order doesn't matter
    [TestCase("NAME: MARIA L. SANTOS", "U001")]        // extra words are fine
    [TestCase("CARLO REYES 2026-0002", "U002")]
    public void FindMatches_MatchesWhenEveryWordOfTheNameIsInTheText(string text, string expectedId)
    {
        // Arrange: the two people in People

        // Act
        var matches = IdScanService.FindMatches(text, People);

        // Assert
        Assert.That(matches.Select(m => m.userID), Is.EqualTo(new[] { expectedId }));
    }

    [TestCase("MARIA")]                // only the first name
    [TestCase("SANTOS")]               // only the last name
    [TestCase("")]
    public void FindMatches_NeedsTheWholeName(string text)
    {
        // Arrange: the two people in People

        // Act
        var matches = IdScanService.FindMatches(text, People);

        // Assert
        Assert.That(matches, Is.Empty);
    }
}

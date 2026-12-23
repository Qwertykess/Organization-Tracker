using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.Services;
using Organization_Tracker_System.Tests.Helpers;

namespace Organization_Tracker_System.Tests.Services;

[TestFixture]
public class AttendanceServiceTests
{
    private TestDb testDb = null!;

    [SetUp]
    public void SetUp()
    {
        testDb = new TestDb();   // fresh sample data before every test
    }

    private AttendanceService CreateService() => new(testDb.NewContext());

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    // ---------- reading ----------

    [Test]
    public void GetAttendanceRows_ListsRegisteredPeopleSortedByName()
    {
        // Arrange
        var service = CreateService();

        // Act
        var rows = service.GetAttendanceRows("E001");

        // Assert
        Assert.That(rows.Select(r => r.fullName), Is.EqualTo(new[] { "Angela Cruz", "Carlo Reyes", "Liza Ramos", "Maria Santos" }));
    }

    [Test]
    public void GetAttendanceRows_IncludesStatusNotesAndContributions()
    {
        // Arrange
        var service = CreateService();

        // Act
        var maria = service.GetAttendanceRows("E001").Single(r => r.userID == "U001");

        // Assert
        Assert.That(maria.status, Is.EqualTo(AttendanceStatus.Present));
        Assert.That(maria.joinType, Is.EqualTo(JoinType.Volunteer));
        Assert.That(maria.notes, Is.EqualTo("Very helpful during the session"));
        Assert.That(maria.contributions.Order(), Is.EqualTo(new[] { "Registration desk", "Workshop facilitator" }));
    }

    [Test]
    public void GetRecentScans_ListsOnlyAttendanceRecordedByIdScan()
    {
        // Arrange
        var service = CreateService();

        // Act
        var scans = service.GetRecentScans();

        // Assert
        Assert.That(scans, Has.Count.EqualTo(1));
        var scan = scans[0];
        Assert.That(scan.fullName, Is.EqualTo("Liza Ramos"));
        Assert.That(scan.detectedText, Is.EqualTo("LIZA RAMOS"));
        Assert.That(scan.eventName, Is.EqualTo("Intro to Python Workshop"));
    }

    // ---------- recording attendance ----------

    [Test]
    public void RecordAttendance_SavesStatusNotesOfficerAndDate()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.RecordAttendance("E002", "U001", AttendanceStatus.Present, "  Arrived early  ", "U010");

        // Assert
        Assert.That(result.Succeeded, Is.True);
        using var db = testDb.NewContext();
        var a = db.Attendance.Find("U001", "E002")!;
        Assert.That(a.attendanceStatus, Is.EqualTo(AttendanceStatus.Present));
        Assert.That(a.officerNotes, Is.EqualTo("Arrived early"));   // trimmed
        Assert.That(a.recordedBy, Is.EqualTo("U010"));
        Assert.That(a.dateRecorded, Is.EqualTo(Today));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void RecordAttendance_SavesBlankNotesAsNull(string? notes)
    {
        // Arrange
        var service = CreateService();

        // Act
        service.RecordAttendance("E001", "U003", AttendanceStatus.Present, notes, "U010");

        // Assert
        using var db = testDb.NewContext();
        Assert.That(db.Attendance.Find("U003", "E001")!.officerNotes, Is.Null);
    }

    [Test]
    public void RecordAttendance_ReturnsNotFound_WhenPersonIsNotRegistered()
    {
        // Arrange: Carlo (U002) did not register for the clean-up drive (E002)
        var service = CreateService();

        // Act
        var result = service.RecordAttendance("E002", "U002", AttendanceStatus.Present, null, "U010");

        // Assert
        Assert.That(result.Status, Is.EqualTo(ResultStatus.NotFound));
    }

    [Test]
    public void RecordScannedAttendance_MarksPresentAndSavesTheUpload()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.RecordScannedAttendance("E002", "U001", "E002_U001.png", "MARIA SANTOS", "U010");

        // Assert
        Assert.That(result.Succeeded, Is.True);
        using var db = testDb.NewContext();
        var a = db.Attendance.Find("U001", "E002")!;
        Assert.That(a.attendanceStatus, Is.EqualTo(AttendanceStatus.Present));
        Assert.That(a.imageFileID, Is.EqualTo("E002_U001.png"));
        Assert.That(a.officerNotes, Is.EqualTo("Verified via ID (OCR)"));   // default note when there was none
        Assert.That(db.IDUploads.Find("E002_U001.png")!.detectedNameByOCR, Is.EqualTo("MARIA SANTOS"));
    }

    [Test]
    public void RecordScannedAttendance_KeepsExistingOfficerNotes()
    {
        // Arrange: Angela (U003) already has the note "No-show" for E001
        var service = CreateService();

        // Act
        service.RecordScannedAttendance("E001", "U003", "E001_U003.png", "ANGELA CRUZ", "U010");

        // Assert
        using var db = testDb.NewContext();
        Assert.That(db.Attendance.Find("U003", "E001")!.officerNotes, Is.EqualTo("No-show"));
    }

    // ---------- contributions ----------

    [Test]
    public void AddContribution_AddsContributionForVolunteer()
    {
        // Arrange: Angela (U003) is a volunteer at the clean-up drive (E002)
        var service = CreateService();

        // Act
        var result = service.AddContribution("E002", "U003", "  Brought trash bags  ");

        // Assert
        Assert.That(result.Succeeded, Is.True);
        using var db = testDb.NewContext();
        Assert.That(db.Contribution.Find("U003", "E002", "Brought trash bags"), Is.Not.Null);   // trimmed
    }

    [Test]
    public void AddContribution_RejectsParticipants()
    {
        // Arrange: Maria (U001) is only a participant at E002
        var service = CreateService();

        // Act
        var result = service.AddContribution("E002", "U001", "Helped out");

        // Assert
        Assert.That(result.Status, Is.EqualTo(ResultStatus.Invalid));
        Assert.That(result.Message, Is.EqualTo("Only volunteers can have contributions."));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("None")]
    public void AddContribution_RejectsEmptyText(string? text)
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.AddContribution("E002", "U003", text);

        // Assert
        Assert.That(result.Status, Is.EqualTo(ResultStatus.Invalid));
        Assert.That(result.Message, Does.StartWith("Contribution not saved"));
    }

    [Test]
    public void AddContribution_RejectsTextLongerThan150Characters()
    {
        // Arrange
        var tooLong = new string('a', 151);
        var justRight = new string('a', 150);

        // Act
        var tooLongResult = CreateService().AddContribution("E002", "U003", tooLong);
        var justRightResult = CreateService().AddContribution("E002", "U003", justRight);

        // Assert
        Assert.That(tooLongResult.Status, Is.EqualTo(ResultStatus.Invalid));
        Assert.That(justRightResult.Succeeded, Is.True);
    }

    [Test]
    public void AddContribution_RejectsDuplicate()
    {
        // Arrange: Maria already has "Registration desk" for E001
        var service = CreateService();

        // Act
        var result = service.AddContribution("E001", "U001", "Registration desk");

        // Assert
        Assert.That(result.Status, Is.EqualTo(ResultStatus.Invalid));
        Assert.That(result.Message, Is.EqualTo("That contribution is already listed."));
    }

    [Test]
    public void AddContribution_ReturnsNotFound_WhenPersonIsNotRegistered()
    {
        // Arrange: Carlo (U002) did not register for E002
        var service = CreateService();

        // Act
        var result = service.AddContribution("E002", "U002", "Helped");

        // Assert
        Assert.That(result.Status, Is.EqualTo(ResultStatus.NotFound));
    }

    [Test]
    public void AddContribution_CreatesAttendanceRow_WhenMissing()
    {
        // Arrange: a new volunteer with no attendance row yet
        using (var setup = testDb.NewContext())
        {
            setup.Registration.Add(new RegistrationModel { userID = "U002", eventID = "E002", joinType = JoinType.Volunteer });
            setup.SaveChanges();
        }

        // Act
        var result = CreateService().AddContribution("E002", "U002", "Carried supplies");

        // Assert
        Assert.That(result.Succeeded, Is.True);
        using var db = testDb.NewContext();
        var a = db.Attendance.Find("U002", "E002");
        Assert.That(a, Is.Not.Null);
        Assert.That(a!.attendanceStatus, Is.EqualTo(AttendanceStatus.Not_Yet_Recorded));
    }

    [Test]
    public void RemoveContribution_RemovesIt()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.RemoveContribution("E001", "U001", "Registration desk");

        // Assert
        Assert.That(result.Succeeded, Is.True);
        using var db = testDb.NewContext();
        Assert.That(db.Contribution.Find("U001", "E001", "Registration desk"), Is.Null);
        Assert.That(db.Contribution.Find("U001", "E001", "Workshop facilitator"), Is.Not.Null);   // the other one stays
    }

    [Test]
    public void RemoveContribution_ReturnsNotFound_WhenItDoesNotExist()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = service.RemoveContribution("E001", "U001", "Not there");

        // Assert
        Assert.That(result.Status, Is.EqualTo(ResultStatus.NotFound));
    }
}

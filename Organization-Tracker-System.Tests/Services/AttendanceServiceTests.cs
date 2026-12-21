using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.Services;
using Organization_Tracker_System.Tests.Helpers;

namespace Organization_Tracker_System.Tests.Services;

public class AttendanceServiceTests
{
    private readonly TestDb testDb = new();

    private AttendanceService CreateService() => new(testDb.NewContext());

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    // ---------- reading ----------

    [Fact]
    public void GetAttendanceRows_ListsRegisteredPeopleSortedByName()
    {
        var rows = CreateService().GetAttendanceRows("E001");

        Assert.Equal(["Angela Cruz", "Carlo Reyes", "Liza Ramos", "Maria Santos"], rows.Select(r => r.fullName));
    }

    [Fact]
    public void GetAttendanceRows_IncludesStatusNotesAndContributions()
    {
        var maria = CreateService().GetAttendanceRows("E001").Single(r => r.userID == "U001");

        Assert.Equal(AttendanceStatus.Present, maria.status);
        Assert.Equal(JoinType.Volunteer, maria.joinType);
        Assert.Equal("Very helpful during the session", maria.notes);
        Assert.Equal(["Registration desk", "Workshop facilitator"], maria.contributions.Order());
    }

    [Fact]
    public void GetRecentScans_ListsOnlyAttendanceRecordedByIdScan()
    {
        var scans = CreateService().GetRecentScans();

        var scan = Assert.Single(scans);
        Assert.Equal("Liza Ramos", scan.fullName);
        Assert.Equal("LIZA RAMOS", scan.detectedText);
        Assert.Equal("Intro to Python Workshop", scan.eventName);
    }

    // ---------- recording attendance ----------

    [Fact]
    public void RecordAttendance_SavesStatusNotesOfficerAndDate()
    {
        var result = CreateService().RecordAttendance("E002", "U001", AttendanceStatus.Present, "  Arrived early  ", "U010");

        Assert.True(result.Succeeded);
        using var db = testDb.NewContext();
        var a = db.Attendance.Find("U001", "E002")!;
        Assert.Equal(AttendanceStatus.Present, a.attendanceStatus);
        Assert.Equal("Arrived early", a.officerNotes);   // trimmed
        Assert.Equal("U010", a.recordedBy);
        Assert.Equal(Today, a.dateRecorded);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RecordAttendance_SavesBlankNotesAsNull(string? notes)
    {
        CreateService().RecordAttendance("E001", "U003", AttendanceStatus.Present, notes, "U010");

        using var db = testDb.NewContext();
        Assert.Null(db.Attendance.Find("U003", "E001")!.officerNotes);
    }

    [Fact]
    public void RecordAttendance_ReturnsNotFound_WhenPersonIsNotRegistered()
    {
        // Carlo (U002) did not register for the clean-up drive (E002)
        var result = CreateService().RecordAttendance("E002", "U002", AttendanceStatus.Present, null, "U010");

        Assert.Equal(ResultStatus.NotFound, result.Status);
    }

    [Fact]
    public void RecordScannedAttendance_MarksPresentAndSavesTheUpload()
    {
        var result = CreateService().RecordScannedAttendance("E002", "U001", "E002_U001.png", "MARIA SANTOS", "U010");

        Assert.True(result.Succeeded);
        using var db = testDb.NewContext();
        var a = db.Attendance.Find("U001", "E002")!;
        Assert.Equal(AttendanceStatus.Present, a.attendanceStatus);
        Assert.Equal("E002_U001.png", a.imageFileID);
        Assert.Equal("Verified via ID (OCR)", a.officerNotes);   // default note when there was none
        Assert.Equal("MARIA SANTOS", db.IDUploads.Find("E002_U001.png")!.detectedNameByOCR);
    }

    [Fact]
    public void RecordScannedAttendance_KeepsExistingOfficerNotes()
    {
        CreateService().RecordScannedAttendance("E001", "U003", "E001_U003.png", "ANGELA CRUZ", "U010");

        using var db = testDb.NewContext();
        Assert.Equal("No-show", db.Attendance.Find("U003", "E001")!.officerNotes);
    }

    // ---------- contributions ----------

    [Fact]
    public void AddContribution_AddsContributionForVolunteer()
    {
        // Angela (U003) is a volunteer at the clean-up drive (E002)
        var result = CreateService().AddContribution("E002", "U003", "  Brought trash bags  ");

        Assert.True(result.Succeeded);
        using var db = testDb.NewContext();
        Assert.NotNull(db.Contribution.Find("U003", "E002", "Brought trash bags"));   // trimmed
    }

    [Fact]
    public void AddContribution_RejectsParticipants()
    {
        // Maria (U001) is only a participant at E002
        var result = CreateService().AddContribution("E002", "U001", "Helped out");

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Equal("Only volunteers can have contributions.", result.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("None")]
    public void AddContribution_RejectsEmptyText(string? text)
    {
        var result = CreateService().AddContribution("E002", "U003", text);

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.StartsWith("Contribution not saved", result.Message);
    }

    [Fact]
    public void AddContribution_RejectsTextLongerThan150Characters()
    {
        Assert.Equal(ResultStatus.Invalid, CreateService().AddContribution("E002", "U003", new string('a', 151)).Status);
        Assert.True(CreateService().AddContribution("E002", "U003", new string('a', 150)).Succeeded);
    }

    [Fact]
    public void AddContribution_RejectsDuplicate()
    {
        var result = CreateService().AddContribution("E001", "U001", "Registration desk");

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Equal("That contribution is already listed.", result.Message);
    }

    [Fact]
    public void AddContribution_ReturnsNotFound_WhenPersonIsNotRegistered()
    {
        Assert.Equal(ResultStatus.NotFound, CreateService().AddContribution("E002", "U002", "Helped").Status);
    }

    [Fact]
    public void AddContribution_CreatesAttendanceRow_WhenMissing()
    {
        // a new volunteer with no attendance row yet
        using (var setup = testDb.NewContext())
        {
            setup.Registration.Add(new RegistrationModel { userID = "U002", eventID = "E002", joinType = JoinType.Volunteer });
            setup.SaveChanges();
        }

        var result = CreateService().AddContribution("E002", "U002", "Carried supplies");

        Assert.True(result.Succeeded);
        using var db = testDb.NewContext();
        var a = db.Attendance.Find("U002", "E002");
        Assert.NotNull(a);
        Assert.Equal(AttendanceStatus.Not_Yet_Recorded, a.attendanceStatus);
    }

    [Fact]
    public void RemoveContribution_RemovesIt()
    {
        var result = CreateService().RemoveContribution("E001", "U001", "Registration desk");

        Assert.True(result.Succeeded);
        using var db = testDb.NewContext();
        Assert.Null(db.Contribution.Find("U001", "E001", "Registration desk"));
        Assert.NotNull(db.Contribution.Find("U001", "E001", "Workshop facilitator"));   // the other one stays
    }

    [Fact]
    public void RemoveContribution_ReturnsNotFound_WhenItDoesNotExist()
    {
        Assert.Equal(ResultStatus.NotFound, CreateService().RemoveContribution("E001", "U001", "Not there").Status);
    }
}

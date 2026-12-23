using Microsoft.EntityFrameworkCore;
using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.ViewModels;

namespace Organization_Tracker_System.Services;

public class AttendanceService(SystemDbContext db) : IAttendanceService
{
    public List<AttendanceRowModel> GetAttendanceRows(string eventId)
    {
        var rows = new List<AttendanceRowModel>();

        foreach (var reg in db.Registration.Where(r => r.eventID == eventId).ToList())
        {
            var user = db.Users.Find(reg.userID);
            if (user == null) continue;

            var row = new AttendanceRowModel
            {
                userID = user.userID,
                fullName = user.fullName,
                joinType = reg.joinType
            };

            var attendance = db.Attendance.Find(reg.userID, reg.eventID);
            if (attendance != null)
            {
                row.status = attendance.attendanceStatus;
                row.notes = attendance.officerNotes;
                row.version = attendance.version;
            }

            row.contributions = db.Contribution
                .Where(c => c.userID == reg.userID && c.eventID == reg.eventID)
                .Select(c => c.contribution)
                .ToList();

            rows.Add(row);
        }

        return rows.OrderBy(r => r.fullName).ToList();
    }

    // people recorded through an ID scan, newest first
    public List<ScanRowModel> GetRecentScans(int count = 20)
    {
        var scanned = new List<ScanRowModel>();

        var rows = db.Attendance
            .Where(a => a.imageFileID != null)
            .OrderByDescending(a => a.dateRecorded)
            .Take(count)
            .ToList();

        foreach (var a in rows)
        {
            var user = db.Users.Find(a.userID);
            var ev = db.Events.Find(a.eventID);
            var upload = db.IDUploads.Find(a.imageFileID!);
            if (user == null || ev == null) continue;

            scanned.Add(new ScanRowModel
            {
                eventName = ev.eventName,
                fullName = user.fullName,
                detectedText = upload?.detectedNameByOCR ?? "",
                status = a.attendanceStatus
            });
        }

        return scanned;
    }

    // version: the row's version when the officer opened the page (Guid.Empty if nothing was recorded yet)
    public ServiceResult RecordAttendance(string eventId, string userId, AttendanceStatus status, string? notes, Guid version, string? officerId)
    {
        if (db.Registration.Find(userId, eventId) == null) return ServiceResult.NotFound();

        // another officer recorded this person after the page was opened
        var existing = db.Attendance.Find(userId, eventId);
        if ((existing?.version ?? Guid.Empty) != version) return AttendanceConflict(userId);

        var attendance = GetOrCreateAttendance(userId, eventId);
        bool isNew = existing == null;

        attendance.attendanceStatus = status;
        attendance.officerNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        attendance.recordedBy = officerId;
        attendance.dateRecorded = DateOnly.FromDateTime(DateTime.Today);
        attendance.version = Guid.NewGuid();

        try
        {
            db.SaveChanges();
        }
        // concurrency: the row changed after it was loaded above.
        // isNew: another officer added the same row at the same moment (duplicate key).
        catch (DbUpdateException ex) when (ex is DbUpdateConcurrencyException || isNew)
        {
            return AttendanceConflict(userId);
        }

        return ServiceResult.Ok("Attendance saved.");
    }

    private ServiceResult AttendanceConflict(string userId)
    {
        var name = db.Users.Find(userId)?.fullName ?? userId;
        return ServiceResult.Conflict(
            $"Another officer changed {name}'s attendance while you had this page open. " +
            "The latest value is shown below: save again if it still needs changing.");
    }

    public ServiceResult RecordScannedAttendance(string eventId, string userId, string imageFileId, string detectedName, string? officerId)
    {
        if (db.Registration.Find(userId, eventId) == null) return ServiceResult.NotFound();

        db.IDUploads.Add(new IDUploadModel { imageFileID = imageFileId, detectedNameByOCR = detectedName });

        var attendance = GetOrCreateAttendance(userId, eventId);
        attendance.attendanceStatus = AttendanceStatus.Present;
        attendance.imageFileID = imageFileId;
        attendance.recordedBy = officerId;
        attendance.dateRecorded = DateOnly.FromDateTime(DateTime.Today);
        attendance.officerNotes ??= "Verified via ID (OCR)";
        attendance.version = Guid.NewGuid();   // pages opened before this scan will get the warning

        try
        {
            db.SaveChanges();
        }
        catch (DbUpdateConcurrencyException)
        {
            return AttendanceConflict(userId);
        }

        return ServiceResult.Ok("Attendance saved.");
    }

    public ServiceResult AddContribution(string eventId, string userId, string? contribution)
    {
        var reg = db.Registration.Find(userId, eventId);
        if (reg == null) return ServiceResult.NotFound();

        if (reg.joinType != JoinType.Volunteer)
            return ServiceResult.Invalid("Only volunteers can have contributions.");

        var error = ValidateContribution(contribution);
        if (error != null) return ServiceResult.Invalid(error);

        var text = contribution!.Trim();
        if (db.Contribution.Any(c => c.userID == userId && c.eventID == eventId && c.contribution == text))
            return ServiceResult.Invalid("That contribution is already listed.");

        // a contribution needs an attendance row, so make one if it is missing
        GetOrCreateAttendance(userId, eventId);

        db.Contribution.Add(new ContributionModel { userID = userId, eventID = eventId, contribution = text });
        db.SaveChanges();

        return ServiceResult.Ok("Contribution added.");
    }

    public ServiceResult RemoveContribution(string eventId, string userId, string contribution)
    {
        var c = db.Contribution.Find(userId, eventId, contribution);
        if (c == null) return ServiceResult.NotFound();

        db.Contribution.Remove(c);
        db.SaveChanges();
        return ServiceResult.Ok("Contribution removed.");
    }

    // returns an error message, or null if the contribution text is fine
    public static string? ValidateContribution(string? contribution)
    {
        var text = (contribution ?? "").Trim();
        if (text == "" || text == "None" || text.Length > 150)
            return "Contribution not saved: write something up to 150 characters.";
        return null;
    }

    // finds the attendance row, or adds a new one
    private AttendanceModel GetOrCreateAttendance(string userId, string eventId)
    {
        var attendance = db.Attendance.Find(userId, eventId);
        if (attendance == null)
        {
            attendance = new AttendanceModel { userID = userId, eventID = eventId };
            db.Attendance.Add(attendance);
        }
        return attendance;
    }
}

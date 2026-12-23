using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.ViewModels;

namespace Organization_Tracker_System.Services;

// Attendance and contributions of the people registered for an event.
public interface IAttendanceService
{
    List<AttendanceRowModel> GetAttendanceRows(string eventId);
    List<ScanRowModel> GetRecentScans(int count = 20);

    ServiceResult RecordAttendance(string eventId, string userId, AttendanceStatus status, string? notes, Guid version, string? officerId);
    ServiceResult RecordScannedAttendance(string eventId, string userId, string imageFileId, string detectedName, string? officerId);

    ServiceResult AddContribution(string eventId, string userId, string? contribution);
    ServiceResult RemoveContribution(string eventId, string userId, string contribution);
}

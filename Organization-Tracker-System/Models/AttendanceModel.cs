using System;
using Organization_Tracker_System.Models.Enums;

namespace Organization_Tracker_System.Models;

// PK: userID, eventID, contribution
// FK:  recordedBy to userID, 
//      userID to userID, 
//      eventID to eventID

public class AttendanceModel
{
    // Attendance
    public string userID { get; set; } = string.Empty;
    public string eventID { get; set; } = string.Empty;
    public AttendanceStatus attendanceStatus { get; set; } = AttendanceStatus.Not_Yet_Recorded;
    public string? officerNotes { get; set; }

    // OCR Detection
    public string? imageFileID { get; set; }
    public string? detectedNameByOCR { get; set; }
    public string recordedBy { get; set; } = string.Empty;
    public DateOnly dateRecorded { get; set; }

    // Declaration of Foreign Keys
    public UserModel? user { get; set; }
    public EventModel? events { get; set; }
    public IDUploadModel? imageID { get; set; }
    public UserModel? officer { get; set; }
}

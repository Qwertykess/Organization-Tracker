using System;
using System.ComponentModel.DataAnnotations;
using Organization_Tracker_System.Models.Enums;

namespace Organization_Tracker_System.Models;

// PK: userID, eventID
// FK:  (userID, eventID) to RegistrationModel,
//      imageFileID to IDUploadModel,
//      recordedBy to UserModel

public class AttendanceModel
{
    [Required, StringLength(10)]
    public string userID { get; set; } = string.Empty;
    [Required, StringLength(10)]
    public string eventID { get; set; } = string.Empty;
    public AttendanceStatus attendanceStatus { get; set; } = AttendanceStatus.Not_Yet_Recorded;
    public string? officerNotes { get; set; }

    // OCR Detection
    [StringLength(255)]
    public string? imageFileID { get; set; }

    // Null until an officer records attendance
    [StringLength(10)]
    public string? recordedBy { get; set; }
    public DateOnly? dateRecorded { get; set; }

    // Gets a new value every time attendance is recorded, so two officers
    // saving the same person at once cannot overwrite each other without a warning.
    [ConcurrencyCheck]
    public Guid version { get; set; }

    // Declaration of Foreign Keys
    public RegistrationModel? registration { get; set; }
    public IDUploadModel? imageID { get; set; }
    public UserModel? officer { get; set; }

    public ICollection<ContributionModel> contributions { get; set; } = new List<ContributionModel>();
}
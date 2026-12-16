using System;
using System.ComponentModel.DataAnnotations;
using Organization_Tracker_System.Models.Enums;

namespace Organization_Tracker_System.Models;

// PK: userID and eventID
// FK:  userID to userID,
//      eventID to eventID
public class RegistrationModel
{
    [Required, StringLength(10)]
    public string userID { get; set; } = string.Empty;
    [Required, StringLength(10)]
    public string eventID { get; set; } = string.Empty;
    public JoinType joinType { get; set; }
    public DateOnly eventRegistrationDate { get; set; } = DateOnly.FromDateTime(DateTime.Now);

    // Declaration of Foreign Keys
    public UserModel? user { get; set; }
    public EventModel? events { get; set; }

    // Same (userID, eventID) pair; null/empty until an officer records them
    public AttendanceModel? attendance { get; set; }
}
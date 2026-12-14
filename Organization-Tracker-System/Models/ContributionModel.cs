using System;
using System.ComponentModel.DataAnnotations;

namespace Organization_Tracker_System.Models;

// PK: userID, eventID, contribution
// FK: (userID, eventID) to AttendanceModel
public class ContributionModel
{
    [Required, StringLength(10)]
    public string userID { get; set; } = string.Empty;
    [Required, StringLength(10)]
    public string eventID { get; set; } = string.Empty;
    [Required, StringLength(150)]
    public string contribution { get; set; } = "None";

    public AttendanceModel? attendance { get; set; }
}
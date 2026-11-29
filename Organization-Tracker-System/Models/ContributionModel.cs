using System;
using System.ComponentModel.DataAnnotations;

namespace Organization_Tracker_System.Models;

public class ContributionModel
{
    // Attendance
    [Required, StringLength(10)]
    public string userID { get; set; } = string.Empty;
    [Required, StringLength(10)]
    public string eventID { get; set; } = string.Empty;
    [StringLength(150)]
    public string contribution { get; set; } = "None";

    // Declaration of Foreign Keys
    public UserModel? user { get; set; }
    public EventModel? events { get; set; }
}

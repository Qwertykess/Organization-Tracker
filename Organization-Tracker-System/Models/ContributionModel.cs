using System;

namespace Organization_Tracker_System.Models;

public class ContributionModel
{
    // Attendance
    public string userID { get; set; } = string.Empty;
    public string eventID { get; set; } = string.Empty;
    public string contribution { get; set; } = "None";

    // Declaration of Foreign Keys
    public UserModel? user { get; set; }
    public EventModel? events { get; set; }
}

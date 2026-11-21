using System;
using Organization_Tracker_System.Models.Enums;

namespace Organization_Tracker_System.Models;

public class RegistrationModel
{
    public string userID { get; set; } = string.Empty;
    public string eventID { get; set; } = string.Empty;
    public JoinType joinType { get; set; }
    public DateOnly eventRegistrationDate { get; set; } = DateOnly.FromDateTime(DateTime.Now);
}

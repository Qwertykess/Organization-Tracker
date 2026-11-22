using System;
using Organization_Tracker_System.Models.Enums;

namespace Organization_Tracker_System.Models;

// PK: userID and eventID
// FK:  userID to userID,
//      eventID to eventID
// 
public class RegistrationModel
{
    public string userID { get; set; } = string.Empty;
    public string eventID { get; set; } = string.Empty;
    public JoinType joinType { get; set; }
    public DateOnly eventRegistrationDate { get; set; } = DateOnly.FromDateTime(DateTime.Now);
    
    // Declaration of Foreign Keys
    public UserModel? user { get; set; }
    public EventsModel? events { get; set; }
}

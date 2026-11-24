using System;

namespace Organization_Tracker_System.Models;

// Maps the individual events to the respective individual hosts 
// PK: eventID and hostName
// FK: eventID to eventID
public class EventHostModel
{
    public string eventID { get; set; } = string.Empty;
    public string hostName { get; set; } = string.Empty;
    
    // Declaration of Foreign Keys
    public EventModel? events { get; set; }
}

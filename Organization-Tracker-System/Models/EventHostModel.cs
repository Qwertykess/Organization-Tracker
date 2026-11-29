using System;
using System.ComponentModel.DataAnnotations;

namespace Organization_Tracker_System.Models;

// Maps the individual events to the respective individual hosts 
// PK: eventID and hostName
// FK: eventID to eventID
public class EventHostModel
{
    [Required, StringLength(10)]
    public string eventID { get; set; } = string.Empty;
    [Required, StringLength(100)]
    public string hostName { get; set; } = string.Empty;
    
    // Declaration of Foreign Keys
    public EventModel? events { get; set; }
}

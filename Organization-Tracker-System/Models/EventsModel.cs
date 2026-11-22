using System;
using Organization_Tracker_System.Models.Enums;

namespace Organization_Tracker_System.Models;

// PK: eventID
// FK:  createdBy to userID,
public class EventsModel
{
    // Event Details
    public string eventID { get; set; } = string.Empty;
    public string eventName { get; set; } = string.Empty;
    public string eventDescription { get; set; } = string.Empty;
    public EventStatus eventStatus { get; set; } = EventStatus.Closed; // Event Registration
    public string createdBy { get; set; } = string.Empty; // The officer who created the event
    
    // Date and Time
    public DateOnly eventDate { get; set; }
    public TimeOnly startTime { get; set; }
    public TimeOnly endTime { get; set; }

    // Slots Available
    public int participantSlots { get; set; }
    public int volunteerSlots { get; set; }

    // Declaration of Foreign Keys
    public UserModel? officer { get; set; }
}   

using System;
using System.ComponentModel.DataAnnotations;
using Organization_Tracker_System.Models.Enums;

namespace Organization_Tracker_System.Models;

// PK: eventID
// FK:  createdBy to userID,
public class EventModel
{
    // Event Details
    [Required, StringLength(10)]
    public string eventID { get; set; } = string.Empty;
    [Required, StringLength(100)]
    public string eventName { get; set; } = string.Empty;
    public string eventDescription { get; set; } = string.Empty;
    [Required]
    public EventStatus eventStatus { get; set; } = EventStatus.Closed; // Event Registration
    [Required, StringLength(10)]
    public string createdBy { get; set; } = string.Empty; // The officer who created the event
    
    // Date and Time
    public DateOnly eventDate { get; set; }
    public TimeOnly startTime { get; set; }
    public TimeOnly endTime { get; set; }

    // Slots Available
    [Range(0,1023)]
    public int participantSlots { get; set; }
    [Range(0,1023)]
    public int volunteerSlots { get; set; }

    // Declaration of Foreign Keys
    public UserModel? officer { get; set; }
}   

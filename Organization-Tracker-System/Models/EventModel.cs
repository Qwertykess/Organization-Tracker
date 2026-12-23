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

    // Gets a new value on every save. If it changed after an officer opened the form,
    // someone else saved first, so that officer's save is refused with a warning.
    [ConcurrencyCheck]
    public Guid version { get; set; }

    // Declaration of Foreign Keys
    public UserModel? officer { get; set; }

    // Event consists of the list of registered participants and has a list of hosts
    public ICollection<RegistrationModel> registrations { get; set; } = new List<RegistrationModel>();
    public ICollection<EventHostModel> hosts { get; set; } = new List<EventHostModel>();

    // Count the participants and olunteers 
    // then compute the available slots for participants and volunteer
    public int Participants => registrations.Count(regParticipant => regParticipant.joinType == JoinType.Participant);
    public int Volunteers => registrations.Count(regVolunteer => regVolunteer.joinType == JoinType.Volunteer);
    public int ParticipantsLeft => participantSlots - Participants;
    public int VolunteersLeft => volunteerSlots - Volunteers;
}
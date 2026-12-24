using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Organization_Tracker_System.Models.Enums;

namespace Organization_Tracker_System.ViewModels;

public class EventItem : IValidatableObject
{
    [ValidateNever]   // empty when adding a new event
    public string eventID { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the event name.")]
    [StringLength(100, ErrorMessage = "The event name can be up to 100 characters.")]
    [Display(Name = "Event name")]
    public string eventName { get; set; } = string.Empty;

    [Display(Name = "Description")]
    public string? eventDescription { get; set; } = string.Empty;

    [Display(Name = "Registration")]
    public EventStatus eventStatus { get; set; } = EventStatus.Open;

    [Display(Name = "Date")]
    public DateOnly eventDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(7));
    [Display(Name = "Start time")]
    public TimeOnly startTime { get; set; } = new(13, 0);
    [Display(Name = "End time")]
    public TimeOnly endTime { get; set; } = new(16, 0);

    [Range(0, 1023, ErrorMessage = "Participant slots must be from 0 to 1023.")]
    [Display(Name = "Participant slots")]
    public int participantSlots { get; set; } = 40;
    [Range(0, 1023, ErrorMessage = "Volunteer slots must be from 0 to 1023.")]
    [Display(Name = "Volunteer slots")]
    public int volunteerSlots { get; set; } = 5;

    public List<string> hosts { get; set; } = new();

    public int Participants { get; set; }
    public int Volunteers { get; set; }
    public int ParticipantsLeft => participantSlots - Participants;
    public int VolunteersLeft => volunteerSlots - Volunteers;

    [Display(Name = "Hosts")]
    public string? HostsCsv
    {
        get => string.Join(", ", hosts);
        set => hosts = (value ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
    }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (endTime <= startTime)
        {
            yield return new ValidationResult("The end time must be after the start time.", [nameof(endTime)]);
        }
    }
}

public class HistoryRow
{
    public string eventName { get; set; } = string.Empty;
    public DateOnly eventDate { get; set; }
    public JoinType joinType { get; set; } = JoinType.Participant;
    public AttendanceStatus attendanceStatus { get; set; } = AttendanceStatus.Not_Yet_Recorded;
    public List<string> contributions { get; set; } = new();
}

public class MemberRow
{
    public string userID { get; set; } = string.Empty;
    public string fullName { get; set; } = string.Empty;
    public string emailAddress { get; set; } = string.Empty;
    public List<HistoryRow> History { get; set; } = new();

    public int Joined => History.Count;
    public int Attended => History.Count(h => h.attendanceStatus == AttendanceStatus.Present);
    public double Rate => Joined == 0 ? 0 : Math.Round(100.0 * Attended / Joined, 1);
}

public class AccountRow
{
    public string userID { get; set; } = string.Empty;
    public string fullName { get; set; } = string.Empty;
    public string emailAddress { get; set; } = string.Empty;
    public AccountRoles accountRole { get; set; } = AccountRoles.Member;
    public AccountStatus accountStatus { get; set; } = AccountStatus.Accepted;
}

public record SchemaColumn(string Column, string Type, string Key);
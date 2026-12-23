using Organization_Tracker_System.Models.Enums;

namespace Organization_Tracker_System.ViewModels;

public class EventItem
{
    public string eventID { get; set; } = string.Empty;
    public string eventName { get; set; } = string.Empty;
    public string eventDescription { get; set; } = string.Empty;
    public EventStatus eventStatus { get; set; } = EventStatus.Open;

    public DateOnly eventDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(7));
    public TimeOnly startTime { get; set; } = new(13, 0);
    public TimeOnly endTime { get; set; } = new(16, 0);

    public int participantSlots { get; set; } = 40;
    public int volunteerSlots { get; set; } = 5;

    public List<string> hosts { get; set; } = new();

    // the event's version when the form was opened (sent back in a hidden field)
    public Guid version { get; set; }

    public int Participants { get; set; }
    public int Volunteers { get; set; }
    public int ParticipantsLeft => participantSlots - Participants;
    public int VolunteersLeft => volunteerSlots - Volunteers;

    public string HostsCsv
    {
        get => string.Join(", ", hosts);
        set => hosts = (value ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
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
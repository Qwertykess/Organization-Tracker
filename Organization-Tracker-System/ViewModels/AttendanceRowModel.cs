using System;
using Organization_Tracker_System.Models.Enums;

namespace Organization_Tracker_System.ViewModels;

public class AttendanceRowModel
{
    public string userID { get; set; } = string.Empty;
    public string fullName { get; set; } = string.Empty;
    public JoinType joinType { get; set; }
    public AttendanceStatus status { get; set; } = AttendanceStatus.Not_Yet_Recorded;
    public string? notes { get; set; }
    public List<string> contributions { get; set; } = new();

    // the attendance row's version when the page was opened (empty if nothing is recorded yet)
    public Guid version { get; set; }
}

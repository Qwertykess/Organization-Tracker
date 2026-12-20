using System;
using Organization_Tracker_System.Models.Enums;
namespace Organization_Tracker_System.ViewModels;

public class ScanRowModel
{    
    public string eventName { get; set; } = string.Empty;
    public string fullName { get; set; } = string.Empty;
    public string detectedText { get; set; } = string.Empty;
    public AttendanceStatus status { get; set; }
}

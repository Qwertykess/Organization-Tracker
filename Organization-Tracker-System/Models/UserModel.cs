using System;
using System.ComponentModel.DataAnnotations;
using Organization_Tracker_System.Models.Enums;

namespace Organization_Tracker_System.Models;

// PK: UserID
// FK:  acceptedBy to userID,
public class UserModel
{
    // acceptedBy, dateVerified, and dateAccepted are nullable for guests
    // dateVerified is when the account successfully passed the email OTP

    // User Information 
    [Required, StringLength(10)]
    public string userID { get; set; } = string.Empty;
    [Required, StringLength(100)]
    public string fullName { get; set; } = string.Empty;
    [Required, StringLength(100)]
    public string emailAddress { get; set; } = string.Empty;
    public AccountRoles accountRole { get; set;} = AccountRoles.Member;

    // Member hisory details
    public ICollection<RegistrationModel> registrations { get; set; } = new List<RegistrationModel>();
    public int Joined => registrations.Count;
    public int Attended => registrations.Count(r => r.attendance?.attendanceStatus == AttendanceStatus.Present);
    public double Rate => Joined == 0 ? 0 : Math.Round(100.0 * Attended / Joined, 1);
}

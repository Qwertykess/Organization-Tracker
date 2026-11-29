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
}

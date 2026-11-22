using System;
using Organization_Tracker_System.Models.Enums;

namespace Organization_Tracker_System.Models;

// PK: UserID
// FK:  acceptedBy to userID,
public class UserModel
{
    // acceptedBy, dateVerified, and dateAccepted are nullable for guests
    // dateVerified is when the account successfully passed the email OTP

    // User Information 
    public string userID { get; set; } = string.Empty;
    public string fullName { get; set; } = string.Empty;
    public string emailAddress { get; set; } = string.Empty;
    public string? passwordHashed { get; set; }

    // Email Verification
    public bool isEmailVerified { get; set; }
    public int? otpCode { get; set; }
    public DateTime? otpExpiry { get; set; }
    public DateOnly? dateVerified { get; set; }
    
    // Account Status
    // After an email is verified, this is up for the officers to accept the account as a member
    public AccountRoles accountRole { get; set;} = AccountRoles.Member;
    public AccountStatus accountStatus { get; set; } = AccountStatus.Guest; 
    public string? acceptedBy { get; set; }

    public DateOnly? dateAccepted { get; set; }
    
    // Declaration of Foreign Keys
    public UserModel? officer { get; set; }
}

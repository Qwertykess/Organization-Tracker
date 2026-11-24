using System;
using Organization_Tracker_System.Models.Enums;

namespace Organization_Tracker_System.Models;

public class UserAccountModel
{
    public string userID { get; set; } = string.Empty;
    public string? passwordHashed { get; set; }

    // Email Verification
    public bool isEmailVerified { get; set; }
    public int? otpCode { get; set; }
    public DateTime? otpExpiry { get; set; }
    public DateOnly? dateVerified { get; set; }

    // Account Status
    // After an email is verified, this is up for the officers to accept the account as a member
    public AccountStatus accountStatus { get; set; } = AccountStatus.Guest; 
    public string? acceptedBy { get; set; }

    public DateOnly? dateAccepted { get; set; }
    
    // Declaration of Foreign Keys
    public UserModel? user { get; set; }
    public UserModel? officer { get; set; }
}

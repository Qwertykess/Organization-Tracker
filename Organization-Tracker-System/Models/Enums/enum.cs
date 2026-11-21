using System;

namespace Organization_Tracker_System.Models.Enums;

public enum AccountRoles
{
    Guest, Member, Officer, Developer
}

public enum AccountStatus
{
    Guest, Pending_Verification, Accepted 
}

public enum EventStatus
{
    Closed, Open, Done
}

public enum JoinType
{
    Participant, Volunteer
}

public enum AttendanceStatus
{
    Not_Yet_Recorded, Present, Absent 
}
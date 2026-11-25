using Organization_Tracker_System.Models.Enums;
using Organization_Tracker_System.ViewModels;

namespace Organization_Tracker_System.Data;

public static class MockData
{
    public static List<EventItem> Events = new()
    {
        new() { eventID="EVT-001", eventName="Intro to Python Workshop", eventDescription="Hands-on beginner Python workshop for members and guests",
                eventDate=new DateOnly(2026,11,14), startTime=new(13,0), endTime=new(16,0),
                Participants=3, Volunteers=1, participantSlots=40, volunteerSlots=5, eventStatus=EventStatus.Done,
                hosts=new(){ "Paolo Mendoza", "Bea Villanueva" } },
        new() { eventID="EVT-002", eventName="Campus Clean-up Drive", eventDescription="Volunteer clean-up activity around the campus grounds",
                eventDate=new DateOnly(2026,12,12), startTime=new(7,0), endTime=new(11,0),
                Participants=1, Volunteers=1, participantSlots=30, volunteerSlots=10, eventStatus=EventStatus.Open,
                hosts=new(){ "Paolo Mendoza" } },
    };

    public static List<MemberRow> Members = new()
    {
        new() { userID="USR-001", fullName="Juan Dela Cruz", emailAddress="juan@email.com", History=new(){
            new(){ eventName="Tech Talk: Intro to Cloud", eventDate=DateOnly.FromDateTime(DateTime.Today.AddDays(-30)), joinType=JoinType.Volunteer, contributions=new(){ "Registration desk" }, attendanceStatus=AttendanceStatus.Present },
            new(){ eventName="Orientation", eventDate=DateOnly.FromDateTime(DateTime.Today.AddDays(-120)), joinType=JoinType.Participant, attendanceStatus=AttendanceStatus.Absent },
            new(){ eventName="Campus Clean-up Drive", eventDate=new DateOnly(2026,12,12), joinType=JoinType.Participant, attendanceStatus=AttendanceStatus.Not_Yet_Recorded } } },
        new() { userID="USR-002", fullName="Maria Santos", emailAddress="maria@email.com", History=new(){
            new(){ eventName="Orientation", eventDate=DateOnly.FromDateTime(DateTime.Today.AddDays(-120)), joinType=JoinType.Participant, attendanceStatus=AttendanceStatus.Present } } },
    };

    public static List<AccountRow> Pending = new()
    {
        new() { userID="USR-004", fullName="Ana Lopez", emailAddress="ana@email.com", accountRole=AccountRoles.Member, accountStatus=AccountStatus.Pending_Verification },

    };

    public static List<AccountRow> Accounts = new()
    {
        new() { userID="USR-001", fullName="Juan Dela Cruz", emailAddress="juan@email.com", accountRole=AccountRoles.Member },
        new() { userID="USR-002", fullName="Maria Santos", emailAddress="maria@email.com", accountRole=AccountRoles.Officer },
        new() { userID="USR-003", fullName="Dev Admin", emailAddress="dev@email.com", accountRole=AccountRoles.Developer },
    };

    public static Dictionary<string, List<SchemaColumn>> Schema = new()
    {
        ["User_Profile"] = new() {
            new("User_ID", "nvarchar(450)", "PK"), new("Full_Name", "nvarchar(max)", ""),
            new("Email_Address", "nvarchar(max)", ""), new("Account_Role", "int (AccountRoles)", "") },
        ["User_Accounts"] = new() {
            new("User_ID", "nvarchar(450)", "PK, FK > User_Profile"), new("Password", "nvarchar(max), null", ""),
            new("Is_Email_Verified", "bit", ""), new("OTP_Code", "int, null", ""), new("OTP_Expires_At", "datetime2, null", ""),
            new("Date_Verified", "date, null", ""), new("Account_Status", "int (AccountStatus)", ""),
            new("Accepted_By", "nvarchar(450), null", "FK > User_Profile"), new("Date_Accepted", "date, null", "") },
        ["Events_Table"] = new() {
            new("Event_ID", "nvarchar(450)", "PK"), new("Event_Name", "nvarchar(max)", ""), new("Event_Description", "nvarchar(max)", ""),
            new("Event_Status", "int (EventStatus)", ""), new("Created_By", "nvarchar(450)", "FK > User_Profile"),
            new("Event_Date", "date", ""), new("Start_Time", "time", ""), new("End_Time", "time", ""),
            new("Participant_Slots", "int", ""), new("Volunteer_Slots", "int", "") },
        ["Event_Hosts_Table"] = new() {
            new("Event_ID", "nvarchar(450)", "PK, FK > Events_Table"), new("Host_Name", "nvarchar(450)", "PK") },
        ["Registration_Table"] = new() {
            new("User_ID", "nvarchar(450)", "PK, FK > User_Profile"), new("Event_ID", "nvarchar(450)", "PK, FK > Events_Table"),
            new("Join_Type", "int (JoinType)", ""), new("Registration_Date", "date", "") },
        ["ID_Uploads"] = new() {
            new("ID_Image_File", "nvarchar(450)", "PK"), new("detectedNameByOCR", "nvarchar(max), null", "") },
        ["Attendance_Table"] = new() {

            new("User_ID", "nvarchar(450)", "PK, FK > User_Profile"), new("Event_ID", "nvarchar(450)", "PK, FK > Events_Table"),
            new("Attendance_Status", "int (AttendanceStatus)", ""), new("Officer_Notes", "nvarchar(max), null", ""),
            new("Image_File_ID", "nvarchar(450), null", "FK > ID_Uploads"), new("detectedNameByOCR", "nvarchar(max), null", ""),
            new("Recorded_By", "nvarchar(450)", "FK > User_Profile"), new("Date_Recorded", "date", "") },
        ["Contribution_Table"] = new() {
            new("User_ID", "nvarchar(450)", "PK, FK > User_Profile"), new("Event_ID", "nvarchar(450)", "PK, FK > Events_Table"),
            new("Contribution", "nvarchar(450)", "PK") },
    };
}
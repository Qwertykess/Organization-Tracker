using Organization_Tracker_System.ViewModels;

namespace Organization_Tracker_System.Data;

public static class DBProperties
{
    public static Dictionary<string, List<SchemaColumn>> Tables = new()
    {
        ["User_Profile"] = new() {
            new("User_ID", "nvarchar(10)", "PK"), 
            new("Full_Name", "nvarchar(100)", ""),
            new("Email_Address", "nvarchar(100)", "Unique"), 
            new("Account_Role", "int (AccountRoles)", "") },

        ["User_Accounts"] = new() {
            new("User_ID", "nvarchar(10)", "PK, FK > User_Profile"), 
            new("Password", "nvarchar(255), null", ""),
            new("Is_Email_Verified", "bit", ""), 
            new("OTP_Code", "nvarchar(6), null", ""),
            new("OTP_Expires_At", "datetime2, null", ""), 
            new("Date_Verified", "date, null", ""),
            new("Account_Status", "int (AccountStatus)", ""), 
            new("Accepted_By", "nvarchar(10), null", "FK > User_Profile"),
            new("Date_Accepted", "date, null", "") },

        ["Events_Table"] = new() {
            new("Event_ID", "nvarchar(10)", "PK"), 
            new("Event_Name", "nvarchar(100)", ""),
            new("Event_Description", "nvarchar(max)", ""), 
            new("Event_Status", "int (EventStatus)", ""),
            new("Created_By", "nvarchar(10)", "FK > User_Profile"), 
            new("Event_Date", "date", ""),
            new("Start_Time", "time", ""), 
            new("End_Time", "time", ""),
            new("Participant_Slots", "int", ""), 
            new("Volunteer_Slots", "int", "") },

        ["Event_Hosts_Table"] = new() {
            new("Event_ID", "nvarchar(10)", "PK, FK > Events_Table"), 
            new("Host_Name", "nvarchar(100)", "PK") },

        ["Registration_Table"] = new() {
            new("User_ID", "nvarchar(10)", "PK, FK > User_Profile"), 
            new("Event_ID", "nvarchar(10)", "PK, FK > Events_Table"),
            new("Join_Type", "int (JoinType)", ""), 
            new("Registration_Date", "date", "") },

        ["ID_Uploads"] = new() {
            new("ID_Image_File", "nvarchar(255)", "PK"), 
            new("OCR_Detected_Name", "nvarchar(100), null", "") },

        ["Attendance_Table"] = new() {
            new("User_ID", "nvarchar(10)", "PK, FK > Registration_Table"), 
            new("Event_ID", "nvarchar(10)", "PK, FK > Registration_Table"),
            new("Attendance_Status", "int (AttendanceStatus)", ""), 
            new("Officer_Notes", "nvarchar(max), null", ""),
            new("Image_File_ID", "nvarchar(255), null", "FK > ID_Uploads"), 
            new("Recorded_By", "nvarchar(10), null", "FK > User_Profile"),
            new("Date_Recorded", "date, null", "") },

        ["Contribution_Table"] = new() {
            new("User_ID", "nvarchar(10)", "PK, FK > Attendance_Table"), 
            new("Event_ID", "nvarchar(10)", "PK, FK > Attendance_Table"),
            new("Contribution", "nvarchar(150)", "PK") },
    };
}
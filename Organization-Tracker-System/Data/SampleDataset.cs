using System;
using Microsoft.AspNetCore.Identity;
using Organization_Tracker_System.Models;
using Organization_Tracker_System.Models.Enums;

namespace Organization_Tracker_System.Data;

// DEV ONLY: sample data from "Student Organization Membership Tracker Tables LATEST.xlsx" (3NF sheet).
// Every account's password is "Password123!".
// Each row is added only if it is not in the database yet, so this is safe to run on every startup.
public static class SampleDataset
{
    public static void Seed(SystemDbContext db)
    {
        var hasher = new PasswordHasher<UserModel>();
        string hash = hasher.HashPassword(new UserModel(), "Password123!");

        // 1. USERS
        AddUser(db, "U001", "Maria Santos",  "maria.santos@email.com",  AccountRoles.Member);
        AddUser(db, "U002", "Carlo Reyes",   "carlo.reyes@email.com",   AccountRoles.Member);
        AddUser(db, "U003", "Angela Cruz",   "angela.cruz@email.com",   AccountRoles.Member);
        AddUser(db, "G001", "Liza Ramos",    "liza.ramos@email.com",    AccountRoles.Guest);
        AddUser(db, "U010", "Paolo Mendoza", "paolo.mendoza@email.com", AccountRoles.Officer);
        AddUser(db, "U020", "Rafael Garcia", "rafael.garcia@email.com", AccountRoles.Developer);

        // 2. USER ACCOUNTS (G001 is a guest, so no account)
        AddAccount(db, hash, "U020", acceptedBy: null,   verified: new DateOnly(2026, 8, 25),  accepted: new DateOnly(2026, 8, 25));
        AddAccount(db, hash, "U010", acceptedBy: "U020", verified: new DateOnly(2026, 9, 1),   accepted: new DateOnly(2026, 9, 2));
        AddAccount(db, hash, "U001", acceptedBy: "U010", verified: new DateOnly(2026, 10, 2),  accepted: new DateOnly(2026, 10, 4));
        AddAccount(db, hash, "U002", acceptedBy: "U010", verified: new DateOnly(2026, 10, 5),  accepted: new DateOnly(2026, 10, 6));
        AddAccount(db, hash, "U003", acceptedBy: "U020", verified: new DateOnly(2026, 10, 7),  accepted: new DateOnly(2026, 10, 9));

        // 3. EVENTS
        AddEvent(db, "E001", "Intro to Python Workshop", "Hands-on beginner Python workshop for members and guests",
                 new DateOnly(2026, 11, 14), new TimeOnly(13, 0), new TimeOnly(16, 0), 40, 5, EventStatus.Done, "U010");
        AddEvent(db, "E002", "Campus Clean-up Drive", "Volunteer clean-up activity around the campus grounds",
                 new DateOnly(2026, 12, 12), new TimeOnly(7, 0), new TimeOnly(11, 0), 30, 10, EventStatus.Open, "U010");

        // 4. EVENT HOSTS
        AddHost(db, "E001", "Paolo Mendoza");
        AddHost(db, "E001", "Bea Villanueva");
        AddHost(db, "E002", "Paolo Mendoza");

        // 5. REGISTRATIONS
        AddRegistration(db, "U001", "E001", JoinType.Volunteer,   new DateOnly(2026, 11, 1));
        AddRegistration(db, "U002", "E001", JoinType.Participant, new DateOnly(2026, 11, 3));
        AddRegistration(db, "U003", "E001", JoinType.Participant, new DateOnly(2026, 11, 4));
        AddRegistration(db, "G001", "E001", JoinType.Participant, new DateOnly(2026, 11, 6));
        AddRegistration(db, "U001", "E002", JoinType.Participant, new DateOnly(2026, 11, 18));
        AddRegistration(db, "U003", "E002", JoinType.Volunteer,   new DateOnly(2026, 11, 19));

        // 6. ID UPLOADS
        if (!db.IDUploads.Any(i => i.imageFileID == "ids/E001_G001.jpg"))
            db.IDUploads.Add(new IDUploadModel { imageFileID = "ids/E001_G001.jpg", detectedNameByOCR = "LIZA RAMOS" });

        // 7. ATTENDANCE
        var e001Day = new DateOnly(2026, 11, 14);
        AddAttendance(db, "U001", "E001", AttendanceStatus.Present, null, "U010", e001Day, "Very helpful during the session");
        AddAttendance(db, "U002", "E001", AttendanceStatus.Present, null, "U010", e001Day, null);
        AddAttendance(db, "U003", "E001", AttendanceStatus.Absent,  null, "U010", e001Day, "No-show");
        AddAttendance(db, "G001", "E001", AttendanceStatus.Present, "ids/E001_G001.jpg", "U010", e001Day, "Verified via ID (OCR)");
        AddAttendance(db, "U001", "E002", AttendanceStatus.Not_Yet_Recorded, null, null, null, null);
        AddAttendance(db, "U003", "E002", AttendanceStatus.Not_Yet_Recorded, null, null, null, null);

        // 8. CONTRIBUTIONS
        AddContribution(db, "U001", "E001", "Registration desk");
        AddContribution(db, "U001", "E001", "Workshop facilitator");

        db.SaveChanges();
    }

    private static void AddUser(SystemDbContext db, string id, string name, string email, AccountRoles role)
    {
        if (db.Users.Any(u => u.userID == id)) return;
        db.Users.Add(new UserModel { userID = id, fullName = name, emailAddress = email, accountRole = role });
    }

    private static void AddAccount(SystemDbContext db, string hash, string id, string? acceptedBy, DateOnly verified, DateOnly accepted)
    {
        if (db.UserAccount.Any(a => a.userID == id)) return;
        db.UserAccount.Add(new UserAccountModel
        {
            userID = id,
            passwordHashed = hash,
            isEmailVerified = true,
            dateVerified = verified,
            accountStatus = AccountStatus.Accepted,
            acceptedBy = acceptedBy,
            dateAccepted = accepted
        });
    }

    private static void AddEvent(SystemDbContext db, string id, string name, string description, DateOnly date,
                                 TimeOnly start, TimeOnly end, int participantSlots, int volunteerSlots,
                                 EventStatus status, string createdBy)
    {
        if (db.Events.Any(e => e.eventID == id)) return;
        db.Events.Add(new EventModel
        {
            eventID = id,
            eventName = name,
            eventDescription = description,
            eventDate = date,
            startTime = start,
            endTime = end,
            participantSlots = participantSlots,
            volunteerSlots = volunteerSlots,
            eventStatus = status,
            createdBy = createdBy
        });
    }

    private static void AddHost(SystemDbContext db, string eventID, string hostName)
    {
        if (db.HostedEvents.Any(h => h.eventID == eventID && h.hostName == hostName)) return;
        db.HostedEvents.Add(new EventHostModel { eventID = eventID, hostName = hostName });
    }

    private static void AddRegistration(SystemDbContext db, string userID, string eventID, JoinType type, DateOnly date)
    {
        if (db.Registration.Any(r => r.userID == userID && r.eventID == eventID)) return;
        db.Registration.Add(new RegistrationModel { userID = userID, eventID = eventID, joinType = type, eventRegistrationDate = date });
    }

    private static void AddAttendance(SystemDbContext db, string userID, string eventID, AttendanceStatus status,
                                      string? imageFileID, string? recordedBy, DateOnly? dateRecorded, string? notes)
    {
        if (db.Attendance.Any(a => a.userID == userID && a.eventID == eventID)) return;
        db.Attendance.Add(new AttendanceModel
        {
            userID = userID,
            eventID = eventID,
            attendanceStatus = status,
            imageFileID = imageFileID,
            recordedBy = recordedBy,
            dateRecorded = dateRecorded,
            officerNotes = notes
        });
    }

    private static void AddContribution(SystemDbContext db, string userID, string eventID, string contribution)
    {
        if (db.Contribution.Any(c => c.userID == userID && c.eventID == eventID && c.contribution == contribution)) return;
        db.Contribution.Add(new ContributionModel { userID = userID, eventID = eventID, contribution = contribution });
    }
}

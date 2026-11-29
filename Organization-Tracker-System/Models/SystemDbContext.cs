using System;
using Microsoft.EntityFrameworkCore;

namespace Organization_Tracker_System.Models;

public class SystemDbContext : DbContext
{
    public SystemDbContext(DbContextOptions<SystemDbContext> options) : base(options)
    {
        
    }

    public DbSet<UserModel> Users { get;set; }
    public DbSet<UserAccountModel> UserAccount { get;set; }
    public DbSet<EventModel> Events { get;set; }
    public DbSet<EventHostModel> HostedEvents { get;set; }
    public DbSet<RegistrationModel> Registration { get;set; }
    public DbSet<IDUploadModel> IDUploads { get;set; }
    public DbSet<AttendanceModel> Attendance { get;set; }
    public DbSet<ContributionModel> Contribution { get;set; }

    // Initializes the table columns and relationships 
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // UserModel class
        modelBuilder.Entity<UserModel>(entity =>
        {
            entity.HasKey(e => e.userID);
            entity.ToTable("User_Profile");
            entity.Property(e => e.userID).HasColumnName("User_ID").HasMaxLength(128);
            entity.Property(e => e.fullName).HasColumnName("Full_Name");
            entity.Property(e => e.emailAddress).HasColumnName("Email_Address");
            entity.Property(e => e.accountRole).HasColumnName("Account_Role");
        });

        // UserAccountModel class
        modelBuilder.Entity<UserAccountModel>(entity =>
        {
            entity.HasKey(e => e.userID);
            entity.ToTable("User_Accounts");
            entity.Property(e => e.userID).HasColumnName("User_ID").HasMaxLength(128);
            entity.Property(e => e.passwordHashed).HasColumnName("Password");

            entity.Property(e => e.isEmailVerified).HasColumnName("Is_Email_Verified");
            entity.Property(e => e.otpCode).HasColumnName("OTP_Code");
            entity.Property(e => e.otpExpiry).HasColumnName("OTP_Expires_At").HasColumnType("DATETIME2");
            entity.Property(e => e.dateVerified).HasColumnName("Date_Verified").HasColumnType("DATE");

            entity.Property(e => e.accountStatus).HasColumnName("Account_Status");
            entity.Property(e => e.acceptedBy).HasColumnName("Accepted_By").HasMaxLength(128);
            entity.Property(e => e.dateAccepted).HasColumnName("Date_Accepted").HasColumnType("DATE");

            entity.HasOne(e => e.user).WithMany().HasForeignKey(e => e.userID);
            entity.HasOne(e => e.officer).WithMany().HasForeignKey(e => e.acceptedBy);
        });

        // EventModel class
        modelBuilder.Entity<EventModel>(entity =>
        {
            entity.HasKey(e => e.eventID);
            entity.ToTable("Events_Table");
            entity.Property(e => e.eventID).HasColumnName("Event_ID").HasMaxLength(128);
            entity.Property(e => e.eventName).HasColumnName("Event_Name");
            entity.Property(e => e.eventDescription).HasColumnName("Event_Description").HasColumnType("NVARCHAR(MAX)");
            entity.Property(e => e.eventStatus).HasColumnName("Event_Status");
            entity.Property(e => e.createdBy).HasColumnName("Created_By").HasMaxLength(128);

            entity.Property(e => e.eventDate).HasColumnName("Event_Date").HasColumnType("DATE");
            entity.Property(e => e.startTime).HasColumnName("Start_Time").HasColumnType("TIME");
            entity.Property(e => e.endTime).HasColumnName("End_Time").HasColumnType("TIME");

            entity.Property(e => e.participantSlots).HasColumnName("Participant_Slots");
            entity.Property(e => e.volunteerSlots).HasColumnName("Volunteer_Slots");

            entity.HasOne(e => e.officer).WithMany().HasForeignKey(e => e.createdBy);
        });

        // EventHostModel class
        modelBuilder.Entity<EventHostModel>(entity =>
        {
            entity.HasKey(e => new { e.eventID, e.hostName });
            entity.ToTable("Event_Hosts_Table");
            entity.Property(e => e.eventID).HasColumnName("Event_ID").HasMaxLength(128);
            entity.Property(e => e.hostName).HasColumnName("Host_Name").HasMaxLength(128);

            entity.HasOne(e => e.events).WithMany().HasForeignKey(e => e.eventID);
        });

        // RegistrationModel class
        modelBuilder.Entity<RegistrationModel>(entity =>
        {
            entity.HasKey(e => new { e.userID, e.eventID });
            entity.ToTable("Registration_Table");
            entity.Property(e => e.userID).HasColumnName("User_ID").HasMaxLength(128);
            entity.Property(e => e.eventID).HasColumnName("Event_ID").HasMaxLength(128);
            entity.Property(e => e.joinType).HasColumnName("Join_Type");
            entity.Property(e => e.eventRegistrationDate).HasColumnName("Registration_Date").HasColumnType("DATE").HasDefaultValueSql("(CAST(GETDATE() AS DATE))");

            entity.HasOne(e => e.user).WithMany().HasForeignKey(e => e.userID);
            entity.HasOne(e => e.events).WithMany().HasForeignKey(e => e.eventID);
        });

        // IDUploadModel class
        modelBuilder.Entity<IDUploadModel>(entity =>
        {
            entity.HasKey(e => e.imageFileID);
            entity.ToTable("ID_Uploads");
            entity.Property(e => e.imageFileID).HasColumnName("ID_Image_File").HasMaxLength(128);
            entity.Property(e => e.detectedNameByOCR).HasColumnName("OCR_Detected_Name");
        });

        // AttendanceModel class
        modelBuilder.Entity<AttendanceModel>(entity =>
        {
            entity.HasKey(e => new { e.userID, e.eventID });
            entity.ToTable("Attendance_Table");
            entity.Property(e => e.eventID).HasColumnName("Event_ID").HasMaxLength(128);
            entity.Property(e => e.userID).HasColumnName("User_ID").HasMaxLength(128);
            entity.Property(e => e.attendanceStatus).HasColumnName("Attendance_Status");

            entity.Property(e => e.imageFileID).HasColumnName("Image_File_ID").HasMaxLength(128);
            entity.Property(e => e.recordedBy).HasColumnName("Recorded_By").HasMaxLength(128);
            entity.Property(e => e.dateRecorded).HasColumnName("Date_Recorded").HasColumnType("DATE");

            entity.Property(e => e.officerNotes).HasColumnName("Officer_Notes");

            entity.HasOne(e => e.user).WithMany().HasForeignKey(e => e.userID);
            entity.HasOne(e => e.imageID).WithMany().HasForeignKey(e => e.imageFileID);
            entity.HasOne(e => e.events).WithMany().HasForeignKey(e => e.eventID);
            entity.HasOne(e => e.officer).WithMany().HasForeignKey(e => e.recordedBy);
        });

        // ContributionModel class
        modelBuilder.Entity<ContributionModel>(entity =>
        {
            entity.HasKey(e => new { e.userID, e.eventID, e.contribution });
            entity.ToTable("Contribution_Table");
            entity.Property(e => e.eventID).HasColumnName("Event_ID").HasMaxLength(128);
            entity.Property(e => e.userID).HasColumnName("User_ID").HasMaxLength(128);
            entity.Property(e => e.contribution).HasColumnName("Contribution").HasMaxLength(128);

            entity.HasOne(e => e.user).WithMany().HasForeignKey(e => e.userID);
            entity.HasOne(e => e.events).WithMany().HasForeignKey(e => e.eventID);
        });
    }
}

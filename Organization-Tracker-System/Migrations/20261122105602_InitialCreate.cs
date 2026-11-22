using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Organization_Tracker_System.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "User_Accounts",
                columns: table => new
                {
                    User_ID = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Full_Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Email_Address = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Password = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Is_Email_Verified = table.Column<bool>(type: "bit", nullable: false),
                    OTP_Code = table.Column<int>(type: "int", nullable: true),
                    OTP_Expires_At = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Date_Verified = table.Column<DateOnly>(type: "date", nullable: true),
                    Account_Role = table.Column<int>(type: "int", nullable: false),
                    Account_Status = table.Column<int>(type: "int", nullable: false),
                    Accepted_By = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    Date_Accepted = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_User_Accounts", x => x.User_ID);
                    table.ForeignKey(
                        name: "FK_User_Accounts_User_Accounts_Accepted_By",
                        column: x => x.Accepted_By,
                        principalTable: "User_Accounts",
                        principalColumn: "User_ID");
                });

            migrationBuilder.CreateTable(
                name: "Events_Table",
                columns: table => new
                {
                    Event_ID = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Event_Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Event_Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Event_Status = table.Column<int>(type: "int", nullable: false),
                    Created_By = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Event_Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Start_Time = table.Column<TimeOnly>(type: "time", nullable: false),
                    End_Time = table.Column<TimeOnly>(type: "time", nullable: false),
                    Participant_Slots = table.Column<int>(type: "int", nullable: false),
                    Volunteer_Slots = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Events_Table", x => x.Event_ID);
                    table.ForeignKey(
                        name: "FK_Events_Table_User_Accounts_Created_By",
                        column: x => x.Created_By,
                        principalTable: "User_Accounts",
                        principalColumn: "User_ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Attendance_Table",
                columns: table => new
                {
                    User_ID = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Event_ID = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Contribution = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Attendance_Status = table.Column<int>(type: "int", nullable: false),
                    Image_File_ID = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OCR_Detected_Name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Recorded_By = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Date_Recorded = table.Column<DateOnly>(type: "date", nullable: false),
                    Officer_Notes = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Attendance_Table", x => new { x.User_ID, x.Event_ID, x.Contribution });
                    table.ForeignKey(
                        name: "FK_Attendance_Table_Events_Table_Event_ID",
                        column: x => x.Event_ID,
                        principalTable: "Events_Table",
                        principalColumn: "Event_ID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Attendance_Table_User_Accounts_Recorded_By",
                        column: x => x.Recorded_By,
                        principalTable: "User_Accounts",
                        principalColumn: "User_ID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Attendance_Table_User_Accounts_User_ID",
                        column: x => x.User_ID,
                        principalTable: "User_Accounts",
                        principalColumn: "User_ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Event_Hosts_Table",
                columns: table => new
                {
                    Event_ID = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Host_Name = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Event_Hosts_Table", x => new { x.Event_ID, x.Host_Name });
                    table.ForeignKey(
                        name: "FK_Event_Hosts_Table_Events_Table_Event_ID",
                        column: x => x.Event_ID,
                        principalTable: "Events_Table",
                        principalColumn: "Event_ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Registration_Table",
                columns: table => new
                {
                    User_ID = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Event_ID = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Join_Type = table.Column<int>(type: "int", nullable: false),
                    Registration_Date = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Registration_Table", x => new { x.User_ID, x.Event_ID });
                    table.ForeignKey(
                        name: "FK_Registration_Table_Events_Table_Event_ID",
                        column: x => x.Event_ID,
                        principalTable: "Events_Table",
                        principalColumn: "Event_ID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Registration_Table_User_Accounts_User_ID",
                        column: x => x.User_ID,
                        principalTable: "User_Accounts",
                        principalColumn: "User_ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Attendance_Table_Event_ID",
                table: "Attendance_Table",
                column: "Event_ID");

            migrationBuilder.CreateIndex(
                name: "IX_Attendance_Table_Recorded_By",
                table: "Attendance_Table",
                column: "Recorded_By");

            migrationBuilder.CreateIndex(
                name: "IX_Events_Table_Created_By",
                table: "Events_Table",
                column: "Created_By");

            migrationBuilder.CreateIndex(
                name: "IX_Registration_Table_Event_ID",
                table: "Registration_Table",
                column: "Event_ID");

            migrationBuilder.CreateIndex(
                name: "IX_User_Accounts_Accepted_By",
                table: "User_Accounts",
                column: "Accepted_By");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Attendance_Table");

            migrationBuilder.DropTable(
                name: "Event_Hosts_Table");

            migrationBuilder.DropTable(
                name: "Registration_Table");

            migrationBuilder.DropTable(
                name: "Events_Table");

            migrationBuilder.DropTable(
                name: "User_Accounts");
        }
    }
}

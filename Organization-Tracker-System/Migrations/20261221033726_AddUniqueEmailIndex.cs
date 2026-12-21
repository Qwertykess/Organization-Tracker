using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Organization_Tracker_System.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueEmailIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_User_Profile_Email_Address",
                table: "User_Profile",
                column: "Email_Address",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_User_Profile_Email_Address",
                table: "User_Profile");
        }
    }
}

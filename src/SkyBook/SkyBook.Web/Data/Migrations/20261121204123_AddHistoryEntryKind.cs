using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SkyBook.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddHistoryEntryKind : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Kind",
                table: "ReportStatusHistory",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: false,
                // Existing rows were all status changes (an empty string would not parse back into the enum).
                defaultValue: "StatusChange");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Kind",
                table: "ReportStatusHistory");
        }
    }
}

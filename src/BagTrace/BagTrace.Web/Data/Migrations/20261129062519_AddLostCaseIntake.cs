using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BagTrace.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLostCaseIntake : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "PassengerDetailsAtUtc",
                table: "LostCases",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReportedAtUtc",
                table: "LostCases",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastCheckInAtUtc",
                table: "ExpectedBags",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PendingReportChanges",
                columns: table => new
                {
                    ReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EditedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    BagType = table.Column<int>(type: "int", nullable: false),
                    Color = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    Brand = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LastSeenLocation = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CancelledAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancellationReason = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PendingReportChanges", x => x.ReportId);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PendingReportChanges");

            migrationBuilder.DropColumn(
                name: "PassengerDetailsAtUtc",
                table: "LostCases");

            migrationBuilder.DropColumn(
                name: "ReportedAtUtc",
                table: "LostCases");

            migrationBuilder.DropColumn(
                name: "LastCheckInAtUtc",
                table: "ExpectedBags");
        }
    }
}

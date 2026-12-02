using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BagTrace.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDeliveryReceipt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DeliveryProblem",
                table: "LostCases",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeliveryProblemReportedAtUtc",
                table: "LostCases",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReceiptConfirmedAtUtc",
                table: "LostCases",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeliveryProblem",
                table: "LostCases");

            migrationBuilder.DropColumn(
                name: "DeliveryProblemReportedAtUtc",
                table: "LostCases");

            migrationBuilder.DropColumn(
                name: "ReceiptConfirmedAtUtc",
                table: "LostCases");
        }
    }
}

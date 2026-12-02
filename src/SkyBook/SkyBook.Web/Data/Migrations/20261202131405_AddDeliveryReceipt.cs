using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SkyBook.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDeliveryReceipt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DeliveryProblemDescription",
                table: "LostBagReports",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeliveryProblemReportedAtUtc",
                table: "LostBagReports",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReceiptConfirmedAtUtc",
                table: "LostBagReports",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeliveryProblemDescription",
                table: "LostBagReports");

            migrationBuilder.DropColumn(
                name: "DeliveryProblemReportedAtUtc",
                table: "LostBagReports");

            migrationBuilder.DropColumn(
                name: "ReceiptConfirmedAtUtc",
                table: "LostBagReports");
        }
    }
}

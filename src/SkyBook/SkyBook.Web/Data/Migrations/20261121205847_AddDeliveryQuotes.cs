using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SkyBook.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDeliveryQuotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DeliveryQuotes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    QuoteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "nchar(3)", fixedLength: true, maxLength: 3, nullable: false),
                    EstimatedDeliveryUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IssuedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MessageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeliveryQuotes", x => x.Id);
                    table.CheckConstraint("CK_DeliveryQuotes_Amount", "[Amount] > 0");
                    table.ForeignKey(
                        name: "FK_DeliveryQuotes_LostBagReports_ReportId",
                        column: x => x.ReportId,
                        principalTable: "LostBagReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryQuotes_QuoteId",
                table: "DeliveryQuotes",
                column: "QuoteId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryQuotes_ReportId_IssuedAtUtc",
                table: "DeliveryQuotes",
                columns: new[] { "ReportId", "IssuedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DeliveryQuotes");
        }
    }
}

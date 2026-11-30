using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BagTrace.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCaseRecoveryWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MatchCandidates_FoundBagId",
                table: "MatchCandidates");

            migrationBuilder.DropIndex(
                name: "IX_Deliveries_LostCaseId",
                table: "Deliveries");

            migrationBuilder.AddColumn<Guid>(
                name: "MatchCandidateId",
                table: "Verifications",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewedBy",
                table: "Verifications",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "DeliveryQuote",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LostCaseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    IssuedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EstimatedDeliveryUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeliveryQuote", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DeliveryQuote_LostCases_LostCaseId",
                        column: x => x.LostCaseId,
                        principalTable: "LostCases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Verifications_MatchCandidateId",
                table: "Verifications",
                column: "MatchCandidateId");

            migrationBuilder.CreateIndex(
                name: "IX_MatchCandidates_FoundBagId",
                table: "MatchCandidates",
                column: "FoundBagId",
                unique: true,
                filter: "[Decision] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_MatchCandidates_LostCaseId",
                table: "MatchCandidates",
                column: "LostCaseId",
                unique: true,
                filter: "[Decision] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Deliveries_LostCaseId",
                table: "Deliveries",
                column: "LostCaseId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DeliveryQuote_LostCaseId_IssuedAtUtc",
                table: "DeliveryQuote",
                columns: new[] { "LostCaseId", "IssuedAtUtc" });

            migrationBuilder.AddForeignKey(
                name: "FK_Verifications_MatchCandidates_MatchCandidateId",
                table: "Verifications",
                column: "MatchCandidateId",
                principalTable: "MatchCandidates",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Verifications_MatchCandidates_MatchCandidateId",
                table: "Verifications");

            migrationBuilder.DropTable(
                name: "DeliveryQuote");

            migrationBuilder.DropIndex(
                name: "IX_Verifications_MatchCandidateId",
                table: "Verifications");

            migrationBuilder.DropIndex(
                name: "IX_MatchCandidates_FoundBagId",
                table: "MatchCandidates");

            migrationBuilder.DropIndex(
                name: "IX_MatchCandidates_LostCaseId",
                table: "MatchCandidates");

            migrationBuilder.DropIndex(
                name: "IX_Deliveries_LostCaseId",
                table: "Deliveries");

            migrationBuilder.DropColumn(
                name: "MatchCandidateId",
                table: "Verifications");

            migrationBuilder.DropColumn(
                name: "ReviewedBy",
                table: "Verifications");

            migrationBuilder.CreateIndex(
                name: "IX_MatchCandidates_FoundBagId",
                table: "MatchCandidates",
                column: "FoundBagId");

            migrationBuilder.CreateIndex(
                name: "IX_Deliveries_LostCaseId",
                table: "Deliveries",
                column: "LostCaseId");
        }
    }
}

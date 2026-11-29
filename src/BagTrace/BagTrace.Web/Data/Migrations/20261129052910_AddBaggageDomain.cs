using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BagTrace.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBaggageDomain : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateTable(
                name: "ExpectedBags",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BagId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TagNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    PassengerName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    FlightNumber = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Origin = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Destination = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    DepartureUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    BagType = table.Column<int>(type: "int", nullable: false),
                    Color = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    WeightKg = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpectedBags", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FoundBags",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Location = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    FoundAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    BagType = table.Column<int>(type: "int", nullable: false),
                    Color = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Brand = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    TagNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    Marks = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PhotoFileName = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FoundBags", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LostCases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TagNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    PassengerName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PassengerEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    PassengerPhone = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    FlightNumber = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Origin = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Destination = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    FlightDateUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    BagType = table.Column<int>(type: "int", nullable: false),
                    Color = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    Brand = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    LastSeenLocation = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ClosedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Resolution = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LostCases", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CaseStatusHistories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LostCaseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ChangedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChangedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CaseStatusHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CaseStatusHistories_LostCases_LostCaseId",
                        column: x => x.LostCaseId,
                        principalTable: "LostCases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Deliveries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LostCaseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    QuoteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TransactionId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ContactPhone = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CourierName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Fee = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    EstimatedDeliveryUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    QuoteExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PaidAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeliveredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Deliveries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Deliveries_LostCases_LostCaseId",
                        column: x => x.LostCaseId,
                        principalTable: "LostCases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MatchCandidates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LostCaseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FoundBagId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false),
                    Reasons = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Decision = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MatchCandidates", x => x.Id);
                    table.CheckConstraint("CK_MatchCandidates_Score", "[Score] BETWEEN 0 AND 100");
                    table.ForeignKey(
                        name: "FK_MatchCandidates_FoundBags_FoundBagId",
                        column: x => x.FoundBagId,
                        principalTable: "FoundBags",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MatchCandidates_LostCases_LostCaseId",
                        column: x => x.LostCaseId,
                        principalTable: "LostCases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Verifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LostCaseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Question = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Answer = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    RequestedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AnsweredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Verifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Verifications_LostCases_LostCaseId",
                        column: x => x.LostCaseId,
                        principalTable: "LostCases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CaseStatusHistories_LostCaseId_ChangedAtUtc",
                table: "CaseStatusHistories",
                columns: new[] { "LostCaseId", "ChangedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Deliveries_LostCaseId",
                table: "Deliveries",
                column: "LostCaseId");

            migrationBuilder.CreateIndex(
                name: "IX_Deliveries_QuoteId",
                table: "Deliveries",
                column: "QuoteId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Deliveries_TransactionId",
                table: "Deliveries",
                column: "TransactionId",
                unique: true,
                filter: "[TransactionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ExpectedBags_FlightNumber_DepartureUtc",
                table: "ExpectedBags",
                columns: new[] { "FlightNumber", "DepartureUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ExpectedBags_TagNumber",
                table: "ExpectedBags",
                column: "TagNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FoundBags_FoundAtUtc",
                table: "FoundBags",
                column: "FoundAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_FoundBags_Reference",
                table: "FoundBags",
                column: "Reference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FoundBags_TagNumber",
                table: "FoundBags",
                column: "TagNumber");

            migrationBuilder.CreateIndex(
                name: "IX_LostCases_ReportId",
                table: "LostCases",
                column: "ReportId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LostCases_Status_CreatedAtUtc",
                table: "LostCases",
                columns: new[] { "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_MatchCandidates_FoundBagId",
                table: "MatchCandidates",
                column: "FoundBagId");

            migrationBuilder.CreateIndex(
                name: "IX_MatchCandidates_LostCaseId_FoundBagId",
                table: "MatchCandidates",
                columns: new[] { "LostCaseId", "FoundBagId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Verifications_LostCaseId_RequestedAtUtc",
                table: "Verifications",
                columns: new[] { "LostCaseId", "RequestedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CaseStatusHistories");

            migrationBuilder.DropTable(
                name: "Deliveries");

            migrationBuilder.DropTable(
                name: "ExpectedBags");

            migrationBuilder.DropTable(
                name: "MatchCandidates");

            migrationBuilder.DropTable(
                name: "Verifications");

            migrationBuilder.DropTable(
                name: "FoundBags");

            migrationBuilder.DropTable(
                name: "LostCases");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "AspNetUsers");
        }
    }
}

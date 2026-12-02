using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BagTrace.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCollectionChoice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CollectionChosenAtUtc",
                table: "LostCases",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CollectionMethod",
                table: "LostCases",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeliveryAddress",
                table: "LostCases",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeliveryContactPhone",
                table: "LostCases",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CollectionChosenAtUtc",
                table: "LostCases");

            migrationBuilder.DropColumn(
                name: "CollectionMethod",
                table: "LostCases");

            migrationBuilder.DropColumn(
                name: "DeliveryAddress",
                table: "LostCases");

            migrationBuilder.DropColumn(
                name: "DeliveryContactPhone",
                table: "LostCases");
        }
    }
}

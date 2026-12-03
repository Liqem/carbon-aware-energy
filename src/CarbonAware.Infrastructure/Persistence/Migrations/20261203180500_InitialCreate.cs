using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CarbonAware.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "NationalActuals",
                columns: table => new
                {
                    PeriodStart = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", nullable: false),
                    ForecastGco2PerKwh = table.Column<int>(type: "int", nullable: true),
                    ActualGco2PerKwh = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NationalActuals", x => x.PeriodStart);
                });

            migrationBuilder.CreateTable(
                name: "Regions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    ShortName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Regions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ForecastSnapshots",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RegionId = table.Column<int>(type: "int", nullable: false),
                    FetchSlot = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", nullable: false),
                    FetchedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", nullable: false),
                    PeriodStart = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", nullable: false),
                    LeadMinutes = table.Column<int>(type: "int", nullable: false),
                    ForecastGco2PerKwh = table.Column<int>(type: "int", nullable: false),
                    IndexLabel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ForecastSnapshots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ForecastSnapshots_Regions_RegionId",
                        column: x => x.RegionId,
                        principalTable: "Regions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Regions",
                columns: new[] { "Id", "ShortName" },
                values: new object[,]
                {
                    { 1, "North Scotland" },
                    { 2, "South Scotland" },
                    { 3, "North West England" },
                    { 4, "North East England" },
                    { 5, "Yorkshire" },
                    { 6, "North Wales & Merseyside" },
                    { 7, "South Wales" },
                    { 8, "West Midlands" },
                    { 9, "East Midlands" },
                    { 10, "East England" },
                    { 11, "South West England" },
                    { 12, "South England" },
                    { 13, "London" },
                    { 14, "South East England" },
                    { 15, "England" },
                    { 16, "Scotland" },
                    { 17, "Wales" },
                    { 18, "GB" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ForecastSnapshots_FetchSlot_RegionId_PeriodStart",
                table: "ForecastSnapshots",
                columns: new[] { "FetchSlot", "RegionId", "PeriodStart" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ForecastSnapshots_RegionId_PeriodStart",
                table: "ForecastSnapshots",
                columns: new[] { "RegionId", "PeriodStart" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ForecastSnapshots");

            migrationBuilder.DropTable(
                name: "NationalActuals");

            migrationBuilder.DropTable(
                name: "Regions");
        }
    }
}

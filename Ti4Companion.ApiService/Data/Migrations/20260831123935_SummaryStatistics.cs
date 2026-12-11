using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ti4Companion.ApiService.Data.Migrations
{
    /// <inheritdoc />
    public partial class SummaryStatistics : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TimeOnTurnSeconds",
                table: "SessionSummaryPlayers",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "SessionSummaryPhases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    SessionSummaryId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Phase = table.Column<int>(type: "INTEGER", nullable: false),
                    Seconds = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SessionSummaryPhases", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SessionSummaryPhases_SessionSummaries_SessionSummaryId",
                        column: x => x.SessionSummaryId,
                        principalTable: "SessionSummaries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SessionSummaryRounds",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    SessionSummaryId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Round = table.Column<int>(type: "INTEGER", nullable: false),
                    Seconds = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SessionSummaryRounds", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SessionSummaryRounds_SessionSummaries_SessionSummaryId",
                        column: x => x.SessionSummaryId,
                        principalTable: "SessionSummaries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SessionSummaries_JoinCode",
                table: "SessionSummaries",
                column: "JoinCode");

            migrationBuilder.CreateIndex(
                name: "IX_SessionSummaryPhases_SessionSummaryId",
                table: "SessionSummaryPhases",
                column: "SessionSummaryId");

            migrationBuilder.CreateIndex(
                name: "IX_SessionSummaryRounds_SessionSummaryId",
                table: "SessionSummaryRounds",
                column: "SessionSummaryId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SessionSummaryPhases");

            migrationBuilder.DropTable(
                name: "SessionSummaryRounds");

            migrationBuilder.DropIndex(
                name: "IX_SessionSummaries_JoinCode",
                table: "SessionSummaries");

            migrationBuilder.DropColumn(
                name: "TimeOnTurnSeconds",
                table: "SessionSummaryPlayers");
        }
    }
}

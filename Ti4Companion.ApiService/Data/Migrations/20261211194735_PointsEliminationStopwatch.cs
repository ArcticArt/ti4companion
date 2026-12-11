using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ti4Companion.ApiService.Data.Migrations
{
    /// <inheritdoc />
    public partial class PointsEliminationStopwatch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Eliminated",
                table: "SessionSummaryPlayers",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "TurnTimerMode",
                table: "SessionSummaries",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "TrackVictoryPoints",
                table: "Sessions",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TurnHandedOverBy",
                table: "Sessions",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TurnTimerMode",
                table: "Sessions",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "VictoryPointGoal",
                table: "Sessions",
                type: "INTEGER",
                nullable: false,
                defaultValue: 10);

            migrationBuilder.AddColumn<bool>(
                name: "Eliminated",
                table: "Players",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "PlayerPointEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    SessionId = table.Column<Guid>(type: "TEXT", nullable: false),
                    PlayerId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Source = table.Column<int>(type: "INTEGER", nullable: false),
                    RefId = table.Column<string>(type: "TEXT", nullable: true),
                    FromPlayerId = table.Column<Guid>(type: "TEXT", nullable: true),
                    Label = table.Column<string>(type: "TEXT", nullable: true),
                    Points = table.Column<int>(type: "INTEGER", nullable: false),
                    Round = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerPointEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlayerPointEntries_Players_PlayerId",
                        column: x => x.PlayerId,
                        principalTable: "Players",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PlayerPointEntries_PlayerId",
                table: "PlayerPointEntries",
                column: "PlayerId");

            migrationBuilder.CreateIndex(
                name: "IX_PlayerPointEntries_SessionId_PlayerId",
                table: "PlayerPointEntries",
                columns: new[] { "SessionId", "PlayerId" });

            // Before this migration "a timer is running" meant TurnTimerSeconds > 0. Carry that over as the
            // countdown it was, on the live sessions and in the archived table options alike.
            migrationBuilder.Sql("UPDATE Sessions SET TurnTimerMode = 1 WHERE TurnTimerSeconds > 0;");
            migrationBuilder.Sql("UPDATE SessionSummaries SET TurnTimerMode = 1 WHERE TurnTimerSeconds > 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PlayerPointEntries");

            migrationBuilder.DropColumn(
                name: "Eliminated",
                table: "SessionSummaryPlayers");

            migrationBuilder.DropColumn(
                name: "TurnTimerMode",
                table: "SessionSummaries");

            migrationBuilder.DropColumn(
                name: "TrackVictoryPoints",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "TurnHandedOverBy",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "TurnTimerMode",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "VictoryPointGoal",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "Eliminated",
                table: "Players");
        }
    }
}

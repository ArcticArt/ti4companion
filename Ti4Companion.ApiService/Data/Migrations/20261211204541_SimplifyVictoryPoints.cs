using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ti4Companion.ApiService.Data.Migrations
{
    /// <inheritdoc />
    public partial class SimplifyVictoryPoints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "VictoryPointAdjustment",
                table: "Players",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            // The itemised entries become the one hand-adjusted number they add up to, so a game already
            // running on the detailed version keeps its totals. Then the table goes.
            migrationBuilder.Sql("UPDATE Players SET VictoryPointAdjustment = COALESCE((SELECT SUM(e.Points) FROM PlayerPointEntries e WHERE e.PlayerId = Players.Id), 0);");

            migrationBuilder.DropTable(
                name: "PlayerPointEntries");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "VictoryPointAdjustment",
                table: "Players");

            migrationBuilder.CreateTable(
                name: "PlayerPointEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    PlayerId = table.Column<Guid>(type: "TEXT", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    FromPlayerId = table.Column<Guid>(type: "TEXT", nullable: true),
                    Label = table.Column<string>(type: "TEXT", nullable: true),
                    Points = table.Column<int>(type: "INTEGER", nullable: false),
                    RefId = table.Column<string>(type: "TEXT", nullable: true),
                    Round = table.Column<int>(type: "INTEGER", nullable: false),
                    SessionId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Source = table.Column<int>(type: "INTEGER", nullable: false)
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
        }
    }
}

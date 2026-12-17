using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Stjaerspil.Portal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RoundsAndScoreLevels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_scores_Game_Points_AchievedAt",
                table: "scores");

            migrationBuilder.DropIndex(
                name: "IX_scores_ProfileId_Game",
                table: "scores");

            migrationBuilder.AddColumn<int>(
                name: "Level",
                table: "scores",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "game_rounds",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Game = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: false),
                    Level = table.Column<int>(type: "integer", nullable: false),
                    Points = table.Column<long>(type: "bigint", nullable: false),
                    Trophy = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    DeviceId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProfileId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_game_rounds", x => x.Id);
                    table.ForeignKey(
                        name: "FK_game_rounds_profiles_ProfileId",
                        column: x => x.ProfileId,
                        principalTable: "profiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_scores_Game_Level_Points_AchievedAt",
                table: "scores",
                columns: new[] { "Game", "Level", "Points", "AchievedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_scores_ProfileId_Game_Level",
                table: "scores",
                columns: new[] { "ProfileId", "Game", "Level" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_game_rounds_CreatedAt",
                table: "game_rounds",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_game_rounds_DeviceId_CreatedAt",
                table: "game_rounds",
                columns: new[] { "DeviceId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_game_rounds_Game_CreatedAt",
                table: "game_rounds",
                columns: new[] { "Game", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_game_rounds_ProfileId",
                table: "game_rounds",
                column: "ProfileId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "game_rounds");

            migrationBuilder.DropIndex(
                name: "IX_scores_Game_Level_Points_AchievedAt",
                table: "scores");

            migrationBuilder.DropIndex(
                name: "IX_scores_ProfileId_Game_Level",
                table: "scores");

            migrationBuilder.DropColumn(
                name: "Level",
                table: "scores");

            migrationBuilder.CreateIndex(
                name: "IX_scores_Game_Points_AchievedAt",
                table: "scores",
                columns: new[] { "Game", "Points", "AchievedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_scores_ProfileId_Game",
                table: "scores",
                columns: new[] { "ProfileId", "Game" },
                unique: true);
        }
    }
}

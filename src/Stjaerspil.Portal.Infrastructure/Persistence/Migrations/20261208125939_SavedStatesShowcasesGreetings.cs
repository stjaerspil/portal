using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Stjaerspil.Portal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SavedStatesShowcasesGreetings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ShowcaseVisible",
                table: "profiles",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateTable(
                name: "saved_states",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Game = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: false),
                    ProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Data = table.Column<string>(type: "text", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_saved_states", x => x.Id);
                    table.ForeignKey(
                        name: "FK_saved_states_profiles_ProfileId",
                        column: x => x.ProfileId,
                        principalTable: "profiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "showcases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Game = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: false),
                    ProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    Data = table.Column<string>(type: "text", nullable: false),
                    PreviewType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    Preview = table.Column<byte[]>(type: "bytea", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    HiddenAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatesDay = table.Column<DateOnly>(type: "date", nullable: false),
                    UpdatesToday = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_showcases", x => x.Id);
                    table.ForeignKey(
                        name: "FK_showcases_profiles_ProfileId",
                        column: x => x.ProfileId,
                        principalTable: "profiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "greetings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Game = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: false),
                    ShowcaseId = table.Column<Guid>(type: "uuid", nullable: false),
                    SenderProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Day = table.Column<DateOnly>(type: "date", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_greetings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_greetings_profiles_SenderProfileId",
                        column: x => x.SenderProfileId,
                        principalTable: "profiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_greetings_showcases_ShowcaseId",
                        column: x => x.ShowcaseId,
                        principalTable: "showcases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_greetings_CreatedAt",
                table: "greetings",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_greetings_SenderProfileId",
                table: "greetings",
                column: "SenderProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_greetings_ShowcaseId_CreatedAt",
                table: "greetings",
                columns: new[] { "ShowcaseId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_greetings_ShowcaseId_SenderProfileId_Day_Kind",
                table: "greetings",
                columns: new[] { "ShowcaseId", "SenderProfileId", "Day", "Kind" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_saved_states_ProfileId_Game_Name",
                table: "saved_states",
                columns: new[] { "ProfileId", "Game", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_showcases_Game_UpdatedAt",
                table: "showcases",
                columns: new[] { "Game", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_showcases_ProfileId_Game",
                table: "showcases",
                columns: new[] { "ProfileId", "Game" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "greetings");

            migrationBuilder.DropTable(
                name: "saved_states");

            migrationBuilder.DropTable(
                name: "showcases");

            migrationBuilder.DropColumn(
                name: "ShowcaseVisible",
                table: "profiles");
        }
    }
}

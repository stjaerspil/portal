using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Stjaerspil.Portal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ApprovedCreatorName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ApprovedCreatorName",
                table: "content_items",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            // Allerede godkendt indhold beholder skaberens navn (hvis det må vises).
            migrationBuilder.Sql("""
                UPDATE content_items c SET "ApprovedCreatorName" = p."FirstName"
                FROM profiles p
                WHERE c."ProfileId" = p."Id" AND c."Status" = 'Approved' AND p."NameMayBeShown";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ApprovedCreatorName",
                table: "content_items");
        }
    }
}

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

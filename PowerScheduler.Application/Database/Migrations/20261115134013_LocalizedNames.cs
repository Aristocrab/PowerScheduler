using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PowerScheduler.Application.Database.Migrations
{
    /// <inheritdoc />
    public partial class LocalizedNames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Name",
                table: "plugins",
                newName: "NameUk");

            migrationBuilder.RenameColumn(
                name: "DisplayName",
                table: "factors",
                newName: "NameUk");

            migrationBuilder.AddColumn<string>(
                name: "NameEn",
                table: "plugins",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "NameEn",
                table: "factors",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            // Existing rows only have one name: keep it in both languages until the plugin that provides it
            // declares real translations (built-in ones and loaded plugins are refreshed at startup).
            migrationBuilder.Sql("UPDATE plugins SET \"NameEn\" = \"NameUk\";");
            migrationBuilder.Sql("UPDATE factors SET \"NameEn\" = \"NameUk\";");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NameEn",
                table: "plugins");

            migrationBuilder.DropColumn(
                name: "NameEn",
                table: "factors");

            migrationBuilder.RenameColumn(
                name: "NameUk",
                table: "plugins",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "NameUk",
                table: "factors",
                newName: "DisplayName");
        }
    }
}

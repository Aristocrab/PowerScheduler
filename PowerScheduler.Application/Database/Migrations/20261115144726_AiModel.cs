using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PowerScheduler.Application.Database.Migrations
{
    /// <inheritdoc />
    public partial class AiModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AiModel",
                table: "scheduler_settings",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AiModel",
                table: "scheduler_settings");
        }
    }
}

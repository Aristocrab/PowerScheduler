using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PowerScheduler.Application.Database.Migrations
{
    /// <inheritdoc />
    public partial class GenerationSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AllowCriticalCuts",
                table: "scheduler_settings",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "AutoGenerationEnabled",
                table: "scheduler_settings",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "HorizonDays",
                table: "scheduler_settings",
                type: "integer",
                nullable: false,
                defaultValue: 2);

            migrationBuilder.AddColumn<int>(
                name: "SlotLengthMinutes",
                table: "scheduler_settings",
                type: "integer",
                nullable: false,
                defaultValue: 60);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AllowCriticalCuts",
                table: "scheduler_settings");

            migrationBuilder.DropColumn(
                name: "AutoGenerationEnabled",
                table: "scheduler_settings");

            migrationBuilder.DropColumn(
                name: "HorizonDays",
                table: "scheduler_settings");

            migrationBuilder.DropColumn(
                name: "SlotLengthMinutes",
                table: "scheduler_settings");
        }
    }
}

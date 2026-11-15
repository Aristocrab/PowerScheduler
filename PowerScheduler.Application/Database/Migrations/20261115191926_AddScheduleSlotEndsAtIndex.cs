using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PowerScheduler.Application.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddScheduleSlotEndsAtIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_schedule_slots_EndsAt",
                table: "schedule_slots",
                column: "EndsAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_schedule_slots_EndsAt",
                table: "schedule_slots");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NodaTime;

#nullable disable

namespace PowerScheduler.Application.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddCalculationJobsAndPlugins : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "plugins",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FileName = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Version = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Enabled = table.Column<bool>(type: "boolean", nullable: false),
                    Loaded = table.Column<bool>(type: "boolean", nullable: false),
                    LoadError = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    FactorKeys = table.Column<string[]>(type: "text[]", nullable: false),
                    SolverKeys = table.Column<string[]>(type: "text[]", nullable: false),
                    CreatedAt = table.Column<Instant>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<Instant>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_plugins", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "schedule_calculation_jobs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ScheduleId = table.Column<Guid>(type: "uuid", nullable: false),
                    SolverKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SlotLength = table.Column<Duration>(type: "interval", nullable: false),
                    OutageSlotsPerQueue = table.Column<int>(type: "integer", nullable: false),
                    MaxConcurrentQueues = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    StartedAt = table.Column<Instant>(type: "timestamp with time zone", nullable: true),
                    FinishedAt = table.Column<Instant>(type: "timestamp with time zone", nullable: true),
                    ResultSlotCount = table.Column<int>(type: "integer", nullable: false),
                    Error = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Warnings = table.Column<string[]>(type: "text[]", nullable: false),
                    CreatedAt = table.Column<Instant>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<Instant>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_schedule_calculation_jobs", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_plugins_FileName",
                table: "plugins",
                column: "FileName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_schedule_calculation_jobs_ScheduleId",
                table: "schedule_calculation_jobs",
                column: "ScheduleId");

            migrationBuilder.CreateIndex(
                name: "IX_schedule_calculation_jobs_Status",
                table: "schedule_calculation_jobs",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "plugins");

            migrationBuilder.DropTable(
                name: "schedule_calculation_jobs");
        }
    }
}

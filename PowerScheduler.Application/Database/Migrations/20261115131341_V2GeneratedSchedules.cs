using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NodaTime;

#nullable disable

namespace PowerScheduler.Application.Database.Migrations
{
    /// <inheritdoc />
    public partial class V2GeneratedSchedules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // v2: schedules are generated only. Everything created by hand before (schedules with their slots,
            // calculation runs) is discarded once; the manual holidays and constraints go with their tables.
            migrationBuilder.Sql("DELETE FROM schedule_calculation_jobs;");
            migrationBuilder.Sql("DELETE FROM schedules;");

            migrationBuilder.DropTable(
                name: "public_holidays");

            migrationBuilder.DropTable(
                name: "schedule_constraints");

            migrationBuilder.DropColumn(
                name: "MaxConcurrentQueues",
                table: "schedule_calculation_jobs");

            migrationBuilder.DropColumn(
                name: "OutageSlotsPerQueue",
                table: "schedule_calculation_jobs");

            migrationBuilder.RenameColumn(
                name: "ScheduleId",
                table: "schedule_calculation_jobs",
                newName: "RegionId");

            migrationBuilder.RenameIndex(
                name: "IX_schedule_calculation_jobs_ScheduleId",
                table: "schedule_calculation_jobs",
                newName: "IX_schedule_calculation_jobs_RegionId");

            migrationBuilder.AddColumn<decimal>(
                name: "CapacityMw",
                table: "regions",
                type: "numeric(12,3)",
                precision: 12,
                scale: 3,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsBuiltIn",
                table: "plugins",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "scheduler_settings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DailyGenerationTime = table.Column<LocalTime>(type: "time", nullable: false),
                    ActiveSolverKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    AiBaseUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    AiApiKeyProtected = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<Instant>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<Instant>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_scheduler_settings", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_schedules_RegionId_StartsAt",
                table: "schedules",
                columns: new[] { "RegionId", "StartsAt" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "scheduler_settings");

            migrationBuilder.DropIndex(
                name: "IX_schedules_RegionId_StartsAt",
                table: "schedules");

            migrationBuilder.DropColumn(
                name: "CapacityMw",
                table: "regions");

            migrationBuilder.DropColumn(
                name: "IsBuiltIn",
                table: "plugins");

            migrationBuilder.RenameColumn(
                name: "RegionId",
                table: "schedule_calculation_jobs",
                newName: "ScheduleId");

            migrationBuilder.RenameIndex(
                name: "IX_schedule_calculation_jobs_RegionId",
                table: "schedule_calculation_jobs",
                newName: "IX_schedule_calculation_jobs_ScheduleId");

            migrationBuilder.AddColumn<int>(
                name: "MaxConcurrentQueues",
                table: "schedule_calculation_jobs",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "OutageSlotsPerQueue",
                table: "schedule_calculation_jobs",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "public_holidays",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<Instant>(type: "timestamp with time zone", nullable: false),
                    Date = table.Column<LocalDate>(type: "date", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    RegionId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAt = table.Column<Instant>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_public_holidays", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "schedule_constraints",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<Instant>(type: "timestamp with time zone", nullable: false),
                    DurationLimit = table.Column<Duration>(type: "interval", nullable: true),
                    GridSectorId = table.Column<Guid>(type: "uuid", nullable: true),
                    Kind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    LoadLimitMw = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: true),
                    QueueId = table.Column<Guid>(type: "uuid", nullable: true),
                    ScheduleId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<Instant>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_schedule_constraints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_schedule_constraints_schedules_ScheduleId",
                        column: x => x.ScheduleId,
                        principalTable: "schedules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_public_holidays_Date_RegionId",
                table: "public_holidays",
                columns: new[] { "Date", "RegionId" });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_constraints_GridSectorId",
                table: "schedule_constraints",
                column: "GridSectorId");

            migrationBuilder.CreateIndex(
                name: "IX_schedule_constraints_QueueId",
                table: "schedule_constraints",
                column: "QueueId");

            migrationBuilder.CreateIndex(
                name: "IX_schedule_constraints_ScheduleId",
                table: "schedule_constraints",
                column: "ScheduleId");
        }
    }
}

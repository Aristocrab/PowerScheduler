using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NodaTime;

#nullable disable

namespace PowerScheduler.Application.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddSchedules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "schedules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RegionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    StartsAt = table.Column<Instant>(type: "timestamp with time zone", nullable: false),
                    EndsAt = table.Column<Instant>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    PublishedAt = table.Column<Instant>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<Instant>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<Instant>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_schedules", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "schedule_constraints",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ScheduleId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    QueueId = table.Column<Guid>(type: "uuid", nullable: true),
                    GridSectorId = table.Column<Guid>(type: "uuid", nullable: true),
                    DurationLimit = table.Column<Duration>(type: "interval", nullable: true),
                    LoadLimitMw = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: true),
                    CreatedAt = table.Column<Instant>(type: "timestamp with time zone", nullable: false),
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

            migrationBuilder.CreateTable(
                name: "schedule_slots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ScheduleId = table.Column<Guid>(type: "uuid", nullable: false),
                    QueueId = table.Column<Guid>(type: "uuid", nullable: false),
                    GridSectorId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartsAt = table.Column<Instant>(type: "timestamp with time zone", nullable: false),
                    EndsAt = table.Column<Instant>(type: "timestamp with time zone", nullable: false),
                    LoadMw = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    CreatedAt = table.Column<Instant>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<Instant>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_schedule_slots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_schedule_slots_schedules_ScheduleId",
                        column: x => x.ScheduleId,
                        principalTable: "schedules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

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

            migrationBuilder.CreateIndex(
                name: "IX_schedule_slots_GridSectorId",
                table: "schedule_slots",
                column: "GridSectorId");

            migrationBuilder.CreateIndex(
                name: "IX_schedule_slots_QueueId",
                table: "schedule_slots",
                column: "QueueId");

            migrationBuilder.CreateIndex(
                name: "IX_schedule_slots_ScheduleId_QueueId",
                table: "schedule_slots",
                columns: new[] { "ScheduleId", "QueueId" });

            migrationBuilder.CreateIndex(
                name: "IX_schedules_RegionId",
                table: "schedules",
                column: "RegionId");

            migrationBuilder.CreateIndex(
                name: "IX_schedules_Status",
                table: "schedules",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "schedule_constraints");

            migrationBuilder.DropTable(
                name: "schedule_slots");

            migrationBuilder.DropTable(
                name: "schedules");
        }
    }
}

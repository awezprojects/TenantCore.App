using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TenantCore.Infrastructure.Persistence.ClinicMigrations
{
    /// <inheritdoc />
    public partial class AddIpdCoreNotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "IpdClinicalNotes",
                schema: "clinic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SeenByDoctorName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    GeneralCondition = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    TemperatureF = table.Column<decimal>(type: "decimal(4,1)", precision: 4, scale: 1, nullable: true),
                    PulsePerMin = table.Column<int>(type: "int", nullable: true),
                    BpSystolic = table.Column<int>(type: "int", nullable: true),
                    BpDiastolic = table.Column<int>(type: "int", nullable: true),
                    Spo2Percent = table.Column<int>(type: "int", nullable: true),
                    Cvs = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Rs = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IpdRegistrationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RecordedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecordedByName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IpdClinicalNotes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IpdClinicalNotes_IpdRegistrations_IpdRegistrationId",
                        column: x => x.IpdRegistrationId,
                        principalSchema: "clinic",
                        principalTable: "IpdRegistrations",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "IpdMonitoringEntries",
                schema: "clinic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SisterName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    BpSystolic = table.Column<int>(type: "int", nullable: true),
                    BpDiastolic = table.Column<int>(type: "int", nullable: true),
                    PulsePerMin = table.Column<int>(type: "int", nullable: true),
                    Bleeding = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UrineOutputMl = table.Column<int>(type: "int", nullable: true),
                    Spo2Percent = table.Column<int>(type: "int", nullable: true),
                    Other = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IpdRegistrationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RecordedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecordedByName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IpdMonitoringEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IpdMonitoringEntries_IpdRegistrations_IpdRegistrationId",
                        column: x => x.IpdRegistrationId,
                        principalSchema: "clinic",
                        principalTable: "IpdRegistrations",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "IpdNursingNotes",
                schema: "clinic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SisterName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IpdRegistrationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RecordedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecordedByName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IpdNursingNotes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IpdNursingNotes_IpdRegistrations_IpdRegistrationId",
                        column: x => x.IpdRegistrationId,
                        principalSchema: "clinic",
                        principalTable: "IpdRegistrations",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "IpdTemperatureEntries",
                schema: "clinic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SisterName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    TemperatureF = table.Column<decimal>(type: "decimal(4,1)", precision: 4, scale: 1, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IpdRegistrationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RecordedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecordedByName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IpdTemperatureEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IpdTemperatureEntries_IpdRegistrations_IpdRegistrationId",
                        column: x => x.IpdRegistrationId,
                        principalSchema: "clinic",
                        principalTable: "IpdRegistrations",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "IpdClinicalNoteItems",
                schema: "clinic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IpdClinicalNoteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Section = table.Column<int>(type: "int", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IpdClinicalNoteItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IpdClinicalNoteItems_IpdClinicalNotes_IpdClinicalNoteId",
                        column: x => x.IpdClinicalNoteId,
                        principalSchema: "clinic",
                        principalTable: "IpdClinicalNotes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionAlertSettings",
                keyColumn: "Id",
                keyValue: new Guid("c3d4e5f6-0001-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 7, 48, 30, 970, DateTimeKind.Utc).AddTicks(2458));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionAlertSettings",
                keyColumn: "Id",
                keyValue: new Guid("c3d4e5f6-0002-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 7, 48, 30, 970, DateTimeKind.Utc).AddTicks(2463));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionAlertSettings",
                keyColumn: "Id",
                keyValue: new Guid("c3d4e5f6-0003-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 7, 48, 30, 970, DateTimeKind.Utc).AddTicks(2466));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionAlertSettings",
                keyColumn: "Id",
                keyValue: new Guid("c3d4e5f6-0004-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 7, 48, 30, 970, DateTimeKind.Utc).AddTicks(2469));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionPlans",
                keyColumn: "Id",
                keyValue: new Guid("b2c3d4e5-0001-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 7, 48, 30, 972, DateTimeKind.Utc).AddTicks(7775));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionPlans",
                keyColumn: "Id",
                keyValue: new Guid("b2c3d4e5-0002-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 7, 48, 30, 972, DateTimeKind.Utc).AddTicks(7786));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionPlans",
                keyColumn: "Id",
                keyValue: new Guid("b2c3d4e5-0003-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 7, 48, 30, 972, DateTimeKind.Utc).AddTicks(7790));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionPlans",
                keyColumn: "Id",
                keyValue: new Guid("b2c3d4e5-0004-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 7, 48, 30, 972, DateTimeKind.Utc).AddTicks(7793));

            migrationBuilder.CreateIndex(
                name: "IX_IpdClinicalNoteItems_ApplicationId_IpdClinicalNoteId",
                schema: "clinic",
                table: "IpdClinicalNoteItems",
                columns: new[] { "ApplicationId", "IpdClinicalNoteId" });

            migrationBuilder.CreateIndex(
                name: "IX_IpdClinicalNoteItems_IpdClinicalNoteId",
                schema: "clinic",
                table: "IpdClinicalNoteItems",
                column: "IpdClinicalNoteId");

            migrationBuilder.CreateIndex(
                name: "IX_IpdClinicalNotes_ApplicationId_IpdRegistrationId_RecordedAt",
                schema: "clinic",
                table: "IpdClinicalNotes",
                columns: new[] { "ApplicationId", "IpdRegistrationId", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_IpdClinicalNotes_IpdRegistrationId",
                schema: "clinic",
                table: "IpdClinicalNotes",
                column: "IpdRegistrationId");

            migrationBuilder.CreateIndex(
                name: "IX_IpdMonitoringEntries_ApplicationId_IpdRegistrationId_RecordedAt",
                schema: "clinic",
                table: "IpdMonitoringEntries",
                columns: new[] { "ApplicationId", "IpdRegistrationId", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_IpdMonitoringEntries_IpdRegistrationId",
                schema: "clinic",
                table: "IpdMonitoringEntries",
                column: "IpdRegistrationId");

            migrationBuilder.CreateIndex(
                name: "IX_IpdNursingNotes_ApplicationId_IpdRegistrationId_RecordedAt",
                schema: "clinic",
                table: "IpdNursingNotes",
                columns: new[] { "ApplicationId", "IpdRegistrationId", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_IpdNursingNotes_IpdRegistrationId",
                schema: "clinic",
                table: "IpdNursingNotes",
                column: "IpdRegistrationId");

            migrationBuilder.CreateIndex(
                name: "IX_IpdTemperatureEntries_ApplicationId_IpdRegistrationId_RecordedAt",
                schema: "clinic",
                table: "IpdTemperatureEntries",
                columns: new[] { "ApplicationId", "IpdRegistrationId", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_IpdTemperatureEntries_IpdRegistrationId",
                schema: "clinic",
                table: "IpdTemperatureEntries",
                column: "IpdRegistrationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IpdClinicalNoteItems",
                schema: "clinic");

            migrationBuilder.DropTable(
                name: "IpdMonitoringEntries",
                schema: "clinic");

            migrationBuilder.DropTable(
                name: "IpdNursingNotes",
                schema: "clinic");

            migrationBuilder.DropTable(
                name: "IpdTemperatureEntries",
                schema: "clinic");

            migrationBuilder.DropTable(
                name: "IpdClinicalNotes",
                schema: "clinic");

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionAlertSettings",
                keyColumn: "Id",
                keyValue: new Guid("c3d4e5f6-0001-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 7, 22, 55, 491, DateTimeKind.Utc).AddTicks(2009));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionAlertSettings",
                keyColumn: "Id",
                keyValue: new Guid("c3d4e5f6-0002-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 7, 22, 55, 491, DateTimeKind.Utc).AddTicks(2164));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionAlertSettings",
                keyColumn: "Id",
                keyValue: new Guid("c3d4e5f6-0003-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 7, 22, 55, 491, DateTimeKind.Utc).AddTicks(2169));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionAlertSettings",
                keyColumn: "Id",
                keyValue: new Guid("c3d4e5f6-0004-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 7, 22, 55, 491, DateTimeKind.Utc).AddTicks(2191));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionPlans",
                keyColumn: "Id",
                keyValue: new Guid("b2c3d4e5-0001-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 7, 22, 55, 494, DateTimeKind.Utc).AddTicks(7495));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionPlans",
                keyColumn: "Id",
                keyValue: new Guid("b2c3d4e5-0002-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 7, 22, 55, 494, DateTimeKind.Utc).AddTicks(7507));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionPlans",
                keyColumn: "Id",
                keyValue: new Guid("b2c3d4e5-0003-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 7, 22, 55, 494, DateTimeKind.Utc).AddTicks(7535));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionPlans",
                keyColumn: "Id",
                keyValue: new Guid("b2c3d4e5-0004-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 7, 22, 55, 494, DateTimeKind.Utc).AddTicks(7540));
        }
    }
}

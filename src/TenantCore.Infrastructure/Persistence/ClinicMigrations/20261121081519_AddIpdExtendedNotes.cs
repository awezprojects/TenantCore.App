using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TenantCore.Infrastructure.Persistence.ClinicMigrations
{
    /// <inheritdoc />
    public partial class AddIpdExtendedNotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "IpdLabResults",
                schema: "clinic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ResultSetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TestCode = table.Column<int>(type: "int", nullable: false),
                    TestName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Value = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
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
                    table.PrimaryKey("PK_IpdLabResults", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IpdLabResults_IpdRegistrations_IpdRegistrationId",
                        column: x => x.IpdRegistrationId,
                        principalSchema: "clinic",
                        principalTable: "IpdRegistrations",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "IpdMedicationChartEntries",
                schema: "clinic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MedicineId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DrugName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Dose = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Route = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SisterName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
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
                    table.PrimaryKey("PK_IpdMedicationChartEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IpdMedicationChartEntries_IpdRegistrations_IpdRegistrationId",
                        column: x => x.IpdRegistrationId,
                        principalSchema: "clinic",
                        principalTable: "IpdRegistrations",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "IpdProcedureRecords",
                schema: "clinic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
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
                    table.PrimaryKey("PK_IpdProcedureRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IpdProcedureRecords_IpdRegistrations_IpdRegistrationId",
                        column: x => x.IpdRegistrationId,
                        principalSchema: "clinic",
                        principalTable: "IpdRegistrations",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "IpdPvExaminations",
                schema: "clinic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DoneByName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    CervicalOs = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Effacement = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Station = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Presentation = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Membranes = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Pelvis = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Caput = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Moulding = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Others = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_IpdPvExaminations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IpdPvExaminations_IpdRegistrations_IpdRegistrationId",
                        column: x => x.IpdRegistrationId,
                        principalSchema: "clinic",
                        principalTable: "IpdRegistrations",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "IpdProcedureRecordItems",
                schema: "clinic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IpdProcedureRecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Section = table.Column<int>(type: "int", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IpdProcedureRecordItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IpdProcedureRecordItems_IpdProcedureRecords_IpdProcedureRecordId",
                        column: x => x.IpdProcedureRecordId,
                        principalSchema: "clinic",
                        principalTable: "IpdProcedureRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionAlertSettings",
                keyColumn: "Id",
                keyValue: new Guid("c3d4e5f6-0001-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 8, 15, 17, 596, DateTimeKind.Utc).AddTicks(5787));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionAlertSettings",
                keyColumn: "Id",
                keyValue: new Guid("c3d4e5f6-0002-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 8, 15, 17, 596, DateTimeKind.Utc).AddTicks(5794));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionAlertSettings",
                keyColumn: "Id",
                keyValue: new Guid("c3d4e5f6-0003-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 8, 15, 17, 596, DateTimeKind.Utc).AddTicks(5798));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionAlertSettings",
                keyColumn: "Id",
                keyValue: new Guid("c3d4e5f6-0004-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 8, 15, 17, 596, DateTimeKind.Utc).AddTicks(5819));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionPlans",
                keyColumn: "Id",
                keyValue: new Guid("b2c3d4e5-0001-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 8, 15, 17, 602, DateTimeKind.Utc).AddTicks(5531));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionPlans",
                keyColumn: "Id",
                keyValue: new Guid("b2c3d4e5-0002-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 8, 15, 17, 602, DateTimeKind.Utc).AddTicks(5567));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionPlans",
                keyColumn: "Id",
                keyValue: new Guid("b2c3d4e5-0003-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 8, 15, 17, 602, DateTimeKind.Utc).AddTicks(5651));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionPlans",
                keyColumn: "Id",
                keyValue: new Guid("b2c3d4e5-0004-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 8, 15, 17, 602, DateTimeKind.Utc).AddTicks(5656));

            migrationBuilder.CreateIndex(
                name: "IX_IpdLabResults_ApplicationId_IpdRegistrationId_RecordedAt",
                schema: "clinic",
                table: "IpdLabResults",
                columns: new[] { "ApplicationId", "IpdRegistrationId", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_IpdLabResults_ApplicationId_IpdRegistrationId_ResultSetId",
                schema: "clinic",
                table: "IpdLabResults",
                columns: new[] { "ApplicationId", "IpdRegistrationId", "ResultSetId" });

            migrationBuilder.CreateIndex(
                name: "IX_IpdLabResults_IpdRegistrationId",
                schema: "clinic",
                table: "IpdLabResults",
                column: "IpdRegistrationId");

            migrationBuilder.CreateIndex(
                name: "IX_IpdMedicationChartEntries_ApplicationId_IpdRegistrationId_RecordedAt",
                schema: "clinic",
                table: "IpdMedicationChartEntries",
                columns: new[] { "ApplicationId", "IpdRegistrationId", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_IpdMedicationChartEntries_IpdRegistrationId",
                schema: "clinic",
                table: "IpdMedicationChartEntries",
                column: "IpdRegistrationId");

            migrationBuilder.CreateIndex(
                name: "IX_IpdProcedureRecordItems_ApplicationId_IpdProcedureRecordId",
                schema: "clinic",
                table: "IpdProcedureRecordItems",
                columns: new[] { "ApplicationId", "IpdProcedureRecordId" });

            migrationBuilder.CreateIndex(
                name: "IX_IpdProcedureRecordItems_IpdProcedureRecordId",
                schema: "clinic",
                table: "IpdProcedureRecordItems",
                column: "IpdProcedureRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_IpdProcedureRecords_ApplicationId_IpdRegistrationId_RecordedAt",
                schema: "clinic",
                table: "IpdProcedureRecords",
                columns: new[] { "ApplicationId", "IpdRegistrationId", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_IpdProcedureRecords_IpdRegistrationId",
                schema: "clinic",
                table: "IpdProcedureRecords",
                column: "IpdRegistrationId");

            migrationBuilder.CreateIndex(
                name: "IX_IpdPvExaminations_ApplicationId_IpdRegistrationId_RecordedAt",
                schema: "clinic",
                table: "IpdPvExaminations",
                columns: new[] { "ApplicationId", "IpdRegistrationId", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_IpdPvExaminations_IpdRegistrationId",
                schema: "clinic",
                table: "IpdPvExaminations",
                column: "IpdRegistrationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IpdLabResults",
                schema: "clinic");

            migrationBuilder.DropTable(
                name: "IpdMedicationChartEntries",
                schema: "clinic");

            migrationBuilder.DropTable(
                name: "IpdProcedureRecordItems",
                schema: "clinic");

            migrationBuilder.DropTable(
                name: "IpdPvExaminations",
                schema: "clinic");

            migrationBuilder.DropTable(
                name: "IpdProcedureRecords",
                schema: "clinic");

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionAlertSettings",
                keyColumn: "Id",
                keyValue: new Guid("c3d4e5f6-0001-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 8, 3, 43, 22, DateTimeKind.Utc).AddTicks(924));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionAlertSettings",
                keyColumn: "Id",
                keyValue: new Guid("c3d4e5f6-0002-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 8, 3, 43, 22, DateTimeKind.Utc).AddTicks(930));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionAlertSettings",
                keyColumn: "Id",
                keyValue: new Guid("c3d4e5f6-0003-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 8, 3, 43, 22, DateTimeKind.Utc).AddTicks(956));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionAlertSettings",
                keyColumn: "Id",
                keyValue: new Guid("c3d4e5f6-0004-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 8, 3, 43, 22, DateTimeKind.Utc).AddTicks(978));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionPlans",
                keyColumn: "Id",
                keyValue: new Guid("b2c3d4e5-0001-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 8, 3, 43, 25, DateTimeKind.Utc).AddTicks(5886));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionPlans",
                keyColumn: "Id",
                keyValue: new Guid("b2c3d4e5-0002-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 8, 3, 43, 25, DateTimeKind.Utc).AddTicks(5895));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionPlans",
                keyColumn: "Id",
                keyValue: new Guid("b2c3d4e5-0003-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 8, 3, 43, 25, DateTimeKind.Utc).AddTicks(5921));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionPlans",
                keyColumn: "Id",
                keyValue: new Guid("b2c3d4e5-0004-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 21, 8, 3, 43, 25, DateTimeKind.Utc).AddTicks(5926));
        }
    }
}

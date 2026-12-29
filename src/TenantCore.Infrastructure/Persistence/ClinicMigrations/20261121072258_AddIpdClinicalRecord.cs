using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TenantCore.Infrastructure.Persistence.ClinicMigrations
{
    /// <inheritdoc />
    public partial class AddIpdClinicalRecord : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "IpdClinicalRecords",
                schema: "clinic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IpdRegistrationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DoctorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DoctorName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    PatientAgeYears = table.Column<int>(type: "int", nullable: true),
                    RelativeName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RelativeRelation = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Lmp = table.Column<DateOnly>(type: "date", nullable: true),
                    EddByLmp = table.Column<DateOnly>(type: "date", nullable: true),
                    EddByUsg = table.Column<DateOnly>(type: "date", nullable: true),
                    MenstrualHistory = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    PostNatalPeriod = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    DischargeType = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    PlannedDischargeAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    FinalizedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FinalizedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FinalizedByName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IpdClinicalRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IpdClinicalRecords_IpdRegistrations_IpdRegistrationId",
                        column: x => x.IpdRegistrationId,
                        principalSchema: "clinic",
                        principalTable: "IpdRegistrations",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "IpdClinicalRecordAddenda",
                schema: "clinic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IpdClinicalRecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    AddedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AddedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AddedByName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IpdClinicalRecordAddenda", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IpdClinicalRecordAddenda_IpdClinicalRecords_IpdClinicalRecordId",
                        column: x => x.IpdClinicalRecordId,
                        principalSchema: "clinic",
                        principalTable: "IpdClinicalRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "IpdClinicalRecordItems",
                schema: "clinic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IpdClinicalRecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Section = table.Column<int>(type: "int", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IpdClinicalRecordItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IpdClinicalRecordItems_IpdClinicalRecords_IpdClinicalRecordId",
                        column: x => x.IpdClinicalRecordId,
                        principalSchema: "clinic",
                        principalTable: "IpdClinicalRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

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

            migrationBuilder.CreateIndex(
                name: "IX_IpdClinicalRecordAddenda_ApplicationId_IpdClinicalRecordId",
                schema: "clinic",
                table: "IpdClinicalRecordAddenda",
                columns: new[] { "ApplicationId", "IpdClinicalRecordId" });

            migrationBuilder.CreateIndex(
                name: "IX_IpdClinicalRecordAddenda_IpdClinicalRecordId",
                schema: "clinic",
                table: "IpdClinicalRecordAddenda",
                column: "IpdClinicalRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_IpdClinicalRecordItems_ApplicationId_IpdClinicalRecordId",
                schema: "clinic",
                table: "IpdClinicalRecordItems",
                columns: new[] { "ApplicationId", "IpdClinicalRecordId" });

            migrationBuilder.CreateIndex(
                name: "IX_IpdClinicalRecordItems_IpdClinicalRecordId_Section_SortOrder",
                schema: "clinic",
                table: "IpdClinicalRecordItems",
                columns: new[] { "IpdClinicalRecordId", "Section", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_IpdClinicalRecords_ApplicationId_IpdRegistrationId",
                schema: "clinic",
                table: "IpdClinicalRecords",
                columns: new[] { "ApplicationId", "IpdRegistrationId" });

            migrationBuilder.CreateIndex(
                name: "IX_IpdClinicalRecords_ApplicationId_PatientId",
                schema: "clinic",
                table: "IpdClinicalRecords",
                columns: new[] { "ApplicationId", "PatientId" });

            migrationBuilder.CreateIndex(
                name: "IX_IpdClinicalRecords_IpdRegistrationId",
                schema: "clinic",
                table: "IpdClinicalRecords",
                column: "IpdRegistrationId",
                unique: true);

            // Hand-written (ipd-clinical-flow D8): guarded global master-list seed — see
            // 20261121072258_AddIpdClinicalRecord.Seed.cs.
            SeedIpdClinicalLookups(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            RemoveIpdClinicalLookups(migrationBuilder);

            migrationBuilder.DropTable(
                name: "IpdClinicalRecordAddenda",
                schema: "clinic");

            migrationBuilder.DropTable(
                name: "IpdClinicalRecordItems",
                schema: "clinic");

            migrationBuilder.DropTable(
                name: "IpdClinicalRecords",
                schema: "clinic");

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionAlertSettings",
                keyColumn: "Id",
                keyValue: new Guid("c3d4e5f6-0001-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 15, 14, 41, 50, 806, DateTimeKind.Utc).AddTicks(1359));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionAlertSettings",
                keyColumn: "Id",
                keyValue: new Guid("c3d4e5f6-0002-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 15, 14, 41, 50, 806, DateTimeKind.Utc).AddTicks(1367));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionAlertSettings",
                keyColumn: "Id",
                keyValue: new Guid("c3d4e5f6-0003-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 15, 14, 41, 50, 806, DateTimeKind.Utc).AddTicks(1370));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionAlertSettings",
                keyColumn: "Id",
                keyValue: new Guid("c3d4e5f6-0004-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 15, 14, 41, 50, 806, DateTimeKind.Utc).AddTicks(1390));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionPlans",
                keyColumn: "Id",
                keyValue: new Guid("b2c3d4e5-0001-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 15, 14, 41, 50, 809, DateTimeKind.Utc).AddTicks(6758));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionPlans",
                keyColumn: "Id",
                keyValue: new Guid("b2c3d4e5-0002-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 15, 14, 41, 50, 809, DateTimeKind.Utc).AddTicks(6855));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionPlans",
                keyColumn: "Id",
                keyValue: new Guid("b2c3d4e5-0003-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 15, 14, 41, 50, 809, DateTimeKind.Utc).AddTicks(6894));

            migrationBuilder.UpdateData(
                schema: "clinic",
                table: "SubscriptionPlans",
                keyColumn: "Id",
                keyValue: new Guid("b2c3d4e5-0004-0000-0000-000000000000"),
                column: "CreatedAt",
                value: new DateTime(2026, 11, 15, 14, 41, 50, 809, DateTimeKind.Utc).AddTicks(6898));
        }
    }
}

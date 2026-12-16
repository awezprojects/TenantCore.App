using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TenantCore.Infrastructure.Persistence.ClinicMigrations
{
    /// <inheritdoc />
    public partial class AddIpdBabyRecordsAndDocumentCounter : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ClinicDocumentNumberCounters",
                schema: "clinic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DocumentType = table.Column<int>(type: "int", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    LastSequence = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicDocumentNumberCounters", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "IpdBabyRecords",
                schema: "clinic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IpdRegistrationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MotherPatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BabyOrder = table.Column<int>(type: "int", nullable: false),
                    Sex = table.Column<int>(type: "int", nullable: false),
                    BirthDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    WeightGrams = table.Column<int>(type: "int", nullable: false),
                    ModeOfBirth = table.Column<int>(type: "int", nullable: false),
                    MctsNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    PrintOnCard = table.Column<bool>(type: "bit", nullable: false),
                    CertificateNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    CertificateIssuedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CertificateIssuedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VoidedCertificateNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    CertificateVoidReason = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    CertificateVoidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CertificateVoidedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IpdBabyRecords", x => x.Id);
                    table.CheckConstraint("CK_IpdBabyRecords_BabyOrder", "[BabyOrder] BETWEEN 1 AND 9");
                    table.CheckConstraint("CK_IpdBabyRecords_WeightGrams", "[WeightGrams] BETWEEN 300 AND 6500");
                    table.ForeignKey(
                        name: "FK_IpdBabyRecords_IpdRegistrations_IpdRegistrationId",
                        column: x => x.IpdRegistrationId,
                        principalSchema: "clinic",
                        principalTable: "IpdRegistrations",
                        principalColumn: "Id");
                });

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

            migrationBuilder.CreateIndex(
                name: "IX_ClinicDocumentNumberCounters_ApplicationId_DocumentType_Year",
                schema: "clinic",
                table: "ClinicDocumentNumberCounters",
                columns: new[] { "ApplicationId", "DocumentType", "Year" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IpdBabyRecords_ApplicationId_BirthDateTime",
                schema: "clinic",
                table: "IpdBabyRecords",
                columns: new[] { "ApplicationId", "BirthDateTime" });

            migrationBuilder.CreateIndex(
                name: "IX_IpdBabyRecords_ApplicationId_CertificateNumber",
                schema: "clinic",
                table: "IpdBabyRecords",
                columns: new[] { "ApplicationId", "CertificateNumber" },
                unique: true,
                filter: "[CertificateNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_IpdBabyRecords_ApplicationId_IpdRegistrationId",
                schema: "clinic",
                table: "IpdBabyRecords",
                columns: new[] { "ApplicationId", "IpdRegistrationId" });

            migrationBuilder.CreateIndex(
                name: "IX_IpdBabyRecords_ApplicationId_MotherPatientId",
                schema: "clinic",
                table: "IpdBabyRecords",
                columns: new[] { "ApplicationId", "MotherPatientId" });

            migrationBuilder.CreateIndex(
                name: "IX_IpdBabyRecords_IpdRegistrationId",
                schema: "clinic",
                table: "IpdBabyRecords",
                column: "IpdRegistrationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClinicDocumentNumberCounters",
                schema: "clinic");

            migrationBuilder.DropTable(
                name: "IpdBabyRecords",
                schema: "clinic");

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
        }
    }
}

using Microsoft.EntityFrameworkCore;
using TenantCore.Domain.Entities;

namespace TenantCore.Infrastructure.Persistence;

public class ClinicDbContext(DbContextOptions<ClinicDbContext> options) : DbContext(options)
{
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<OpdRegistration> OpdRegistrations => Set<OpdRegistration>();
    public DbSet<OpdRegistrationNumberCounter> OpdRegistrationNumberCounters => Set<OpdRegistrationNumberCounter>();
    public DbSet<IpdRegistration> IpdRegistrations => Set<IpdRegistration>();
    public DbSet<IpdBedTransferHistory> IpdBedTransferHistories => Set<IpdBedTransferHistory>();
    public DbSet<IpdDeposit> IpdDeposits => Set<IpdDeposit>();
    public DbSet<IpdParticular> IpdParticulars => Set<IpdParticular>();
    public DbSet<IpdPayment> IpdPayments => Set<IpdPayment>();
    public DbSet<IpdClinicalRecord> IpdClinicalRecords => Set<IpdClinicalRecord>();
    public DbSet<IpdClinicalRecordItem> IpdClinicalRecordItems => Set<IpdClinicalRecordItem>();
    public DbSet<IpdClinicalRecordAddendum> IpdClinicalRecordAddenda => Set<IpdClinicalRecordAddendum>();
    public DbSet<IpdClinicalNote> IpdClinicalNotes => Set<IpdClinicalNote>();
    public DbSet<IpdClinicalNoteItem> IpdClinicalNoteItems => Set<IpdClinicalNoteItem>();
    public DbSet<IpdNursingNote> IpdNursingNotes => Set<IpdNursingNote>();
    public DbSet<IpdTemperatureEntry> IpdTemperatureEntries => Set<IpdTemperatureEntry>();
    public DbSet<IpdMonitoringEntry> IpdMonitoringEntries => Set<IpdMonitoringEntry>();
    public DbSet<IpdBabyRecord> IpdBabyRecords => Set<IpdBabyRecord>();
    public DbSet<ClinicDocumentNumberCounter> ClinicDocumentNumberCounters => Set<ClinicDocumentNumberCounter>();
    public DbSet<IpdPvExamination> IpdPvExaminations => Set<IpdPvExamination>();
    public DbSet<IpdMedicationChartEntry> IpdMedicationChartEntries => Set<IpdMedicationChartEntry>();
    public DbSet<IpdLabResult> IpdLabResults => Set<IpdLabResult>();
    public DbSet<IpdProcedureRecord> IpdProcedureRecords => Set<IpdProcedureRecord>();
    public DbSet<IpdProcedureRecordItem> IpdProcedureRecordItems => Set<IpdProcedureRecordItem>();
    public DbSet<IpdDocument> IpdDocuments => Set<IpdDocument>();
    public DbSet<ClinicFeeConfig> ClinicFeeConfigs => Set<ClinicFeeConfig>();
    public DbSet<MedicineType> MedicineTypes => Set<MedicineType>();
    public DbSet<MedicineDosageForm> MedicineDosageForms => Set<MedicineDosageForm>();
    public DbSet<Medicine> Medicines => Set<Medicine>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<PrescriptionItem> PrescriptionItems => Set<PrescriptionItem>();
    public DbSet<PrescriptionReport> PrescriptionReports => Set<PrescriptionReport>();
    public DbSet<MedicineBundle> MedicineBundles => Set<MedicineBundle>();
    public DbSet<MedicineBundleItem> MedicineBundleItems => Set<MedicineBundleItem>();
    public DbSet<ObstetricPrescriptionData> ObstetricPrescriptionData => Set<ObstetricPrescriptionData>();
    public DbSet<DosageRemark> DosageRemarks => Set<DosageRemark>();
    public DbSet<PrescriptionConfig> PrescriptionConfigs => Set<PrescriptionConfig>();
    public DbSet<DoctorProfile> DoctorProfiles => Set<DoctorProfile>();
    public DbSet<DoctorSpeciality> DoctorSpecialities => Set<DoctorSpeciality>();
    public DbSet<Ward> Wards => Set<Ward>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Bed> Beds => Set<Bed>();
    public DbSet<ClinicUsgTemplate> ClinicUsgTemplates => Set<ClinicUsgTemplate>();
    public DbSet<PregnancyTenure> PregnancyTenures => Set<PregnancyTenure>();
    public DbSet<UsgTemplateRow> UsgTemplateRows => Set<UsgTemplateRow>();
    public DbSet<DoctorFeeConfig> DoctorFeeConfigs => Set<DoctorFeeConfig>();
    public DbSet<Particular> Particulars => Set<Particular>();
    public DbSet<OpdParticular> OpdParticulars => Set<OpdParticular>();
    public DbSet<OpdPayment> OpdPayments => Set<OpdPayment>();
    public DbSet<ExpenseCategory> ExpenseCategories => Set<ExpenseCategory>();
    public DbSet<ExpenseRecord> ExpenseRecords => Set<ExpenseRecord>();
    public DbSet<CounterSession> CounterSessions => Set<CounterSession>();
    public DbSet<AmountHandover> AmountHandovers => Set<AmountHandover>();
    public DbSet<ClinicFeatureFlags> ClinicFeatureFlags => Set<ClinicFeatureFlags>();
    public DbSet<ClinicAccount> ClinicAccounts => Set<ClinicAccount>();
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<ClinicPlanOffer> ClinicPlanOffers => Set<ClinicPlanOffer>();
    public DbSet<ClinicSubscription> ClinicSubscriptions => Set<ClinicSubscription>();
    public DbSet<SubscriptionAlertSetting> SubscriptionAlertSettings => Set<SubscriptionAlertSetting>();
    public DbSet<HistoryLookupItem> HistoryLookupItems => Set<HistoryLookupItem>();
    public DbSet<State> States => Set<State>();
    public DbSet<City> Cities => Set<City>();
    public DbSet<ClinicLocation> ClinicLocations => Set<ClinicLocation>();
    public DbSet<VitalPresetLookupItem> VitalPresetLookupItems => Set<VitalPresetLookupItem>();
    public DbSet<ClinicOnboardingRequest> ClinicOnboardingRequests => Set<ClinicOnboardingRequest>();
    public DbSet<SubscriptionPayment> SubscriptionPayments => Set<SubscriptionPayment>();
    public DbSet<WorkflowTask> WorkflowTasks => Set<WorkflowTask>();
    public DbSet<PaymentWebhookEvent> PaymentWebhookEvents => Set<PaymentWebhookEvent>();
    public DbSet<ClinicWallet> ClinicWallets => Set<ClinicWallet>();
    public DbSet<ClinicWalletTransaction> ClinicWalletTransactions => Set<ClinicWalletTransaction>();
    public DbSet<ClinicUsageRate> ClinicUsageRates => Set<ClinicUsageRate>();
    public DbSet<ClinicUsageRecord> ClinicUsageRecords => Set<ClinicUsageRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ClinicDbContext).Assembly);
    }
}

namespace TenantCore.Shared.Enums;

// Dual role (ipd-clinical-flow D3): this is both the master-list type of a HistoryLookupItem
// AND the section key of an IPD clinical-record / note item, so a section and its master list
// share one key with no mapping layer. Values are persisted as ints in HistoryLookupItems and
// the IPD item tables — append only, never renumber or reuse a value.
public enum HistoryItemType
{
    MenstrualHistory = 1,
    PastMedicalHistory = 2,
    FamilyHistory = 3,
    PerAbdomen = 4,
    PerVaginum = 5,
    SurgicalHistory = 6,
    PerSpeculum = 7,
    Diagnosis = 8,
    Investigation = 9,

    // ── IPD clinical flow (ipd-clinical-flow) ──
    PresentingComplaint = 10,   // printed as "History" on the discharge card; "Complaints" on progress notes
    ObstetricHistory = 11,
    ClinicalExamination = 12,
    Instruction = 13,
    ModeOfDelivery = 14,
    ProcedureDone = 15,
    TreatedWith = 16,
    Complication = 17,
    ConditionAtDischarge = 18,
    AdviceOnDischarge = 19,
    DischargeType = 20,
    BabyDetail = 21,
    Drug = 22,                  // drug-chart fallback when the clinic has no matching Medicine
    Surgeon = 23,
    Assistant = 24,
    Anaesthetist = 25,
    Sister = 26
}

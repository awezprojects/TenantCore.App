using TenantCore.Shared.Enums;

namespace TenantCore.Web.Client.Helpers;

/// <summary>ipd-clinical-flow: display labels for every master-list type (Clinical Lists settings, chip fields).</summary>
public static class HistoryItemTypeLabels
{
    public static string Label(HistoryItemType type) => type switch
    {
        HistoryItemType.MenstrualHistory => "Menstrual history",
        HistoryItemType.PastMedicalHistory => "Past history",
        HistoryItemType.FamilyHistory => "Family history",
        HistoryItemType.PerAbdomen => "Per abdomen",
        HistoryItemType.PerVaginum => "Per vaginum",
        HistoryItemType.SurgicalHistory => "Surgical history",
        HistoryItemType.PerSpeculum => "Per speculum",
        HistoryItemType.Diagnosis => "Diagnosis",
        HistoryItemType.Investigation => "Investigation",
        HistoryItemType.PresentingComplaint => "Presenting history / complaints",
        HistoryItemType.ObstetricHistory => "Obstetric history",
        HistoryItemType.ClinicalExamination => "Clinical examination",
        HistoryItemType.Instruction => "Instructions",
        HistoryItemType.ModeOfDelivery => "Mode of delivery",
        HistoryItemType.ProcedureDone => "Procedure done",
        HistoryItemType.TreatedWith => "Treated with",
        HistoryItemType.Complication => "Complications",
        HistoryItemType.ConditionAtDischarge => "Condition at discharge",
        HistoryItemType.AdviceOnDischarge => "Advice on discharge",
        HistoryItemType.DischargeType => "Type of discharge",
        HistoryItemType.BabyDetail => "Baby details",
        HistoryItemType.Drug => "Drugs (fallback list)",
        HistoryItemType.Surgeon => "Surgeons",
        HistoryItemType.Assistant => "Assistants",
        HistoryItemType.Anaesthetist => "Anaesthetists",
        HistoryItemType.Sister => "Sisters",
        _ => type.ToString()
    };
}

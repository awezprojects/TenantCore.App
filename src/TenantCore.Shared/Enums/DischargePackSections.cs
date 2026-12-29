namespace TenantCore.Shared.Enums;

// ipd-clinical-flow (spec §4, Q1): what the discharge pack prints. Persisted as an int bit set on
// ClinicFeatureFlags.DischargePackDefaultSections — append new bits only, never renumber.
[Flags]
public enum DischargePackSections
{
    None = 0,
    Card = 1,
    ClinicalNotes = 2,
    Investigations = 4,
    Procedures = 8,
    PvNotes = 16,
    NursingNotes = 32,
    TemperatureChart = 64,
    MonitoringChart = 128,
    DrugChart = 256,

    // Q1 default: card, doctor's notes, investigation values and procedure record ticked;
    // nurse notes and the charts available but off.
    Default = Card | ClinicalNotes | Investigations | Procedures,
    All = Card | ClinicalNotes | Investigations | Procedures | PvNotes | NursingNotes | TemperatureChart | MonitoringChart | DrugChart
}

namespace TenantCore.Shared.Enums;

// ipd-clinical-flow (spec §3 "Investigations"): one IpdLabResult row per test value. Display name
// and unit live in Dtos/IpdClinical/LabTestCatalogue. Persisted as int — append only.
public enum LabTestCode
{
    Hb = 1,
    Tlc = 2,
    Platelets = 3,
    BloodGroup = 4,
    Bilirubin = 5,
    Sgot = 6,
    Sgpt = 7,
    Alp = 8,
    TotalProtein = 9,
    Albumin = 10,
    Globulin = 11,
    AgRatio = 12,
    Pt = 13,
    MeanPt = 14,
    Aptt = 15,
    Control = 16,
    Urea = 17,
    Creatinine = 18,
    Bun = 19,
    GlucoseFasting = 20,
    GlucosePostMeal2h = 21,
    GlucoseRandom = 22,
    UrineRoutine = 23,
    Other = 99
}

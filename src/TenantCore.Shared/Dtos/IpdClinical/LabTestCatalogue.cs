using TenantCore.Shared.Enums;

namespace TenantCore.Shared.Dtos.IpdClinical;

/// <summary>ipd-clinical-flow: display name, unit and print order of every lab test — shared by server and client.</summary>
public static class LabTestCatalogue
{
    public sealed record LabTestInfo(LabTestCode Code, string Name, string? Unit);

    public static readonly IReadOnlyList<LabTestInfo> All =
    [
        new(LabTestCode.Hb, "Hb", "g/dL"),
        new(LabTestCode.Tlc, "TLC", "/cumm"),
        new(LabTestCode.Platelets, "Platelets", "lakh/cumm"),
        new(LabTestCode.BloodGroup, "Blood group", null),
        new(LabTestCode.Bilirubin, "Bilirubin", "mg/dL"),
        new(LabTestCode.Sgot, "SGOT", "U/L"),
        new(LabTestCode.Sgpt, "SGPT", "U/L"),
        new(LabTestCode.Alp, "ALP", "U/L"),
        new(LabTestCode.TotalProtein, "Total protein", "g/dL"),
        new(LabTestCode.Albumin, "Albumin", "g/dL"),
        new(LabTestCode.Globulin, "Globulin", "g/dL"),
        new(LabTestCode.AgRatio, "A/G ratio", null),
        new(LabTestCode.Pt, "PT", "sec"),
        new(LabTestCode.MeanPt, "Mean PT", "sec"),
        new(LabTestCode.Aptt, "APTT", "sec"),
        new(LabTestCode.Control, "Control", "sec"),
        new(LabTestCode.Urea, "Urea", "mg/dL"),
        new(LabTestCode.Creatinine, "Creatinine", "mg/dL"),
        new(LabTestCode.Bun, "BUN", "mg/dL"),
        new(LabTestCode.GlucoseFasting, "Glucose (fasting)", "mg/dL"),
        new(LabTestCode.GlucosePostMeal2h, "Glucose (2 h post meal)", "mg/dL"),
        new(LabTestCode.GlucoseRandom, "Glucose (random)", "mg/dL"),
        new(LabTestCode.UrineRoutine, "Urine routine", null),
        new(LabTestCode.Other, "Other", null)
    ];

    private static readonly Dictionary<LabTestCode, LabTestInfo> ByCode = All.ToDictionary(t => t.Code);

    public static LabTestInfo Get(LabTestCode code) => ByCode.TryGetValue(code, out var info) ? info : new(code, code.ToString(), null);

    /// <summary>Print order (catalogue order), Other last.</summary>
    public static int Order(LabTestCode code) => code == LabTestCode.Other ? int.MaxValue : (int)code;
}

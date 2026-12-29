using TenantCore.Shared.Enums;

namespace TenantCore.Web.Client.Helpers;

/// <summary>ipd-clinical-flow: display labels for <see cref="ModeOfBirth"/> (spec §5).</summary>
public static class ModeOfBirthLabels
{
    public static string Label(ModeOfBirth mode) => mode switch
    {
        ModeOfBirth.Normal => "Normal",
        ModeOfBirth.Vacuum => "Vacuum",
        ModeOfBirth.Forceps => "Forceps",
        ModeOfBirth.Lscs => "LSCS",
        ModeOfBirth.LscsWithTubalLigation => "LSCS with tubal ligation",
        ModeOfBirth.StillBirth => "Still birth",
        _ => mode.ToString()
    };
}

namespace TenantCore.Shared.Enums;

// ipd-clinical-flow (spec §5). A fixed list (not a master list) because the "deliveries by type"
// register counts by it. Persisted as int — append only, never renumber.
public enum ModeOfBirth
{
    Normal = 1,
    Vacuum = 2,
    Forceps = 3,
    Lscs = 4,
    LscsWithTubalLigation = 5,
    StillBirth = 6
}

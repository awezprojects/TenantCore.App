namespace TenantCore.Shared.Authorization;

public static class AppRoles
{
    // Clinic roles
    public const string Pharmacist = "Pharmacist";
    public const string LabTechnician = "Lab Technician";
    public const string Nurse = "Nurse";
    public const string Doctor = "Doctor";
    public const string ClinicAdmin = "Clinic Admin";
    public const string ClinicManager = "Clinic Manager";
    public const string Receptionist = "Receptionist";

    // Super-admin (cross-application system administrator)
    public const string SystemAdmin = "System Admin";

    // Roles that can register/update patients and create OPD/IPD registrations
    public static readonly string[] ReceptionRoles =
        [Receptionist, ClinicAdmin, ClinicManager, SystemAdmin];

    // Roles that can perform clinical actions such as patient discharge
    public static readonly string[] ClinicalRoles =
        [Doctor, ClinicAdmin, ClinicManager, SystemAdmin];

    // All active clinic staff — reception + clinical combined (e.g. update OPD status)
    public static readonly string[] ClinicStaffRoles =
        [Receptionist, Doctor, ClinicAdmin, ClinicManager, SystemAdmin];

    // ipd-clinical-flow D4: nurses are deliberately NOT added to ClinicStaffRoles — that group
    // already guards discharge, IPD reports and OPD status changes. These two groups exist only
    // for the IPD clinical endpoints.

    // Roles that can write nursing notes, vitals charts and the drug chart
    public static readonly string[] NursingRoles =
        [Nurse, Doctor, ClinicAdmin, ClinicManager, SystemAdmin];

    // Everyone involved in an inpatient's care — read and print IPD clinical data
    public static readonly string[] IpdCareTeamRoles =
        [Nurse, Receptionist, Doctor, ClinicAdmin, ClinicManager, SystemAdmin];
}

public static class AuthPolicies
{
    // Any authenticated user (all clinic roles)
    public const string RequireAuthenticated = "RequireAuthenticated";

    // Clinic Admin only (fee config, admin-level settings)
    public const string RequireClinicAdmin = "RequireClinicAdmin";

    // Receptionist + Clinic Admin + Clinic Manager (register patients, create OPD/IPD)
    public const string RequireReception = "RequireReception";

    // Doctor + Clinic Admin + Clinic Manager (clinical decisions e.g. discharge)
    public const string RequireClinical = "RequireClinical";

    // DEF-MR-11: same clinical roles as RequireClinical, but checked across ALL of the user's
    // clinics rather than only the currently selected one (no X-Application-Id/route clinic id
    // needed). For actions on the user's own global profile — not any one clinic's data — that a
    // doctor should be able to perform without first selecting a clinic.
    public const string RequireAnyClinical = "RequireAnyClinical";

    // All clinic staff — reception + clinical (e.g. OPD status updates by any staff)
    public const string RequireClinicStaff = "RequireClinicStaff";

    // Nurse + Doctor + Clinic Admin + Clinic Manager — nursing notes, vitals, drug chart (ipd-clinical-flow)
    public const string RequireNursing = "RequireNursing";

    // Nurse + Receptionist + Doctor + admins — read/print IPD clinical data (ipd-clinical-flow)
    public const string RequireIpdCareTeam = "RequireIpdCareTeam";

    // System Admin only — genuine cross-tenant/platform operations (e.g. listing every clinic
    // in the system). Not scoped to any single applicationId, so ClinicRoleRequirement (which
    // checks the route/header-derived clinic) does not apply here.
    public const string RequireSystemAdmin = "RequireSystemAdmin";
}

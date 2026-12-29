using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using TenantCore.Api.Controllers;
using TenantCore.Shared.Authorization;

namespace TenantCore.Api.Tests.Controllers;

/// <summary>
/// DEF-IPDC-04: these reads return patient names, fees, vitals and prescriptions. They used to need
/// only a login (RequireAuthenticated), so a Nurse-only user could read the OPD queue, patients,
/// prescriptions and admissions. They now need RequireClinicStaff, which leaves Nurse out (see
/// IpdClinicalRoleGroupTests). The one exception is a single admission by id: the IPD clinical page
/// header needs it for nurses too, so it uses RequireIpdCareTeam.
/// </summary>
public class PatientDataReadPolicyTests
{
    [Theory]
    [InlineData(typeof(OpdRegistrationsController), nameof(OpdRegistrationsController.GetAll))]
    [InlineData(typeof(OpdRegistrationsController), nameof(OpdRegistrationsController.GetById))]
    [InlineData(typeof(OpdRegistrationsController), nameof(OpdRegistrationsController.GetDoctorCount))]
    [InlineData(typeof(PatientsController), nameof(PatientsController.GetAll))]
    [InlineData(typeof(PatientsController), nameof(PatientsController.GetById))]
    [InlineData(typeof(PrescriptionsController), nameof(PrescriptionsController.GetAll))]
    [InlineData(typeof(PrescriptionsController), nameof(PrescriptionsController.GetById))]
    [InlineData(typeof(PrescriptionsController), nameof(PrescriptionsController.GetByOpdId))]
    [InlineData(typeof(PregnancyTenuresController), nameof(PregnancyTenuresController.GetOverdue))]
    [InlineData(typeof(PregnancyTenuresController), nameof(PregnancyTenuresController.GetActiveForPatient))]
    [InlineData(typeof(PregnancyTenuresController), nameof(PregnancyTenuresController.GetForPatient))]
    [InlineData(typeof(IpdRegistrationsController), nameof(IpdRegistrationsController.GetAll))]
    [InlineData(typeof(IpdRegistrationsController), nameof(IpdRegistrationsController.GetBedHistory))]
    [InlineData(typeof(IpdDepositsController), nameof(IpdDepositsController.GetByRegistration))]
    [InlineData(typeof(IpdParticularsController), nameof(IpdParticularsController.GetByRegistration))]
    [InlineData(typeof(OpdParticularsController), nameof(OpdParticularsController.GetByOpd))]
    public void PatientDataRead_RequiresClinicStaff(Type controller, string action)
        => PoliciesOf(controller, action).Should().Contain(AuthPolicies.RequireClinicStaff);

    [Fact]
    public void SingleAdmissionRead_RequiresIpdCareTeam_SoNursesCanOpenTheClinicalPage()
        => PoliciesOf(typeof(IpdRegistrationsController), nameof(IpdRegistrationsController.GetById))
            .Should().ContainSingle().Which.Should().Be(AuthPolicies.RequireIpdCareTeam);

    [Fact]
    public void ClinicStaffRoles_StillLeaveOutNurse()
        => AppRoles.ClinicStaffRoles.Should().NotContain(AppRoles.Nurse);

    private static IReadOnlyList<string?> PoliciesOf(Type controller, string action)
    {
        var method = controller.GetMethod(action);
        method.Should().NotBeNull($"{controller.Name}.{action} must exist");
        return method!.GetCustomAttributes(typeof(AuthorizeAttribute), inherit: false)
            .Cast<AuthorizeAttribute>()
            .Select(a => a.Policy)
            .ToList();
    }
}

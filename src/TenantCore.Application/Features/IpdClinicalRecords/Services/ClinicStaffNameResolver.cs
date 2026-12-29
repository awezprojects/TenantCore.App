using Microsoft.Extensions.Logging;
using TenantCore.Application.Common.Exceptions;
using TenantCore.Application.Services;

namespace TenantCore.Application.Features.IpdClinicalRecords.Services;

public sealed class ClinicStaffNameResolver(
    IAuthApplicationService authApplicationService,
    ILogger<ClinicStaffNameResolver> logger) : IClinicStaffNameResolver
{
    public const string FallbackName = "Clinic staff";
    public const int MaxNameLength = 150;

    // Scoped service → one roster fetch per request even if a handler asks more than once.
    private readonly Dictionary<Guid, IReadOnlyDictionary<Guid, string>> _rosterByClinic = [];

    public async Task<string> GetDisplayNameAsync(Guid applicationId, Guid userId, CancellationToken ct = default)
    {
        if (userId == Guid.Empty) return FallbackName;

        if (!_rosterByClinic.TryGetValue(applicationId, out var roster))
        {
            roster = await LoadRosterAsync(applicationId, ct);
            _rosterByClinic[applicationId] = roster;
        }

        return roster.TryGetValue(userId, out var name) ? name : FallbackName;
    }

    private async Task<IReadOnlyDictionary<Guid, string>> LoadRosterAsync(Guid applicationId, CancellationToken ct)
    {
        try
        {
            var staff = await authApplicationService.GetClinicStaffDirectoryAsync(applicationId, roles: null, ct);
            return staff
                .Where(s => s.UserId != Guid.Empty && !string.IsNullOrWhiteSpace(s.FullName))
                .GroupBy(s => s.UserId)
                .ToDictionary(g => g.Key, g => Truncate(g.First().FullName.Trim()));
        }
        catch (AuthApiException ex)
        {
            // Identifiers only (ADR-011) — never the roster contents.
            logger.LogWarning(ex, "Staff directory lookup failed for application {ApplicationId} (status {StatusCode}); using fallback author name.",
                applicationId, ex.StatusCode);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Staff directory unreachable for application {ApplicationId}; using fallback author name.", applicationId);
        }

        return new Dictionary<Guid, string>();
    }

    private static string Truncate(string name) => name.Length <= MaxNameLength ? name : name[..MaxNameLength];
}

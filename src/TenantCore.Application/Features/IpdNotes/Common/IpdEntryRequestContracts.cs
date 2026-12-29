namespace TenantCore.Application.Features.IpdNotes.Common;

/// <summary>Shape shared by every "list one admission's entries" query (lets one handler base serve all types).</summary>
public interface IIpdEntryListQuery
{
    Guid IpdRegistrationId { get; }
    Guid ApplicationId { get; }
    DateTime? FromUtc { get; }
    DateTime? ToUtc { get; }
}

/// <summary>Shape shared by every "soft-delete one entry" command.</summary>
public interface IIpdEntryDeleteCommand
{
    Guid IpdRegistrationId { get; }
    Guid NoteId { get; }
    Guid ApplicationId { get; }
    Guid UserId { get; }
}

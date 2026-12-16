using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdClinicalRecords.Services;
using TenantCore.Application.Features.IpdNotes.Handlers;
using TenantCore.Application.Features.IpdNotes.Services;
using TenantCore.Application.Services;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Exceptions;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Application.Features.IpdDocuments;

public static class IpdDocumentTranslator
{
    public static IpdDocumentDto ToDto(IpdDocument d) => new(
        d.Id, d.IpdRegistrationId, d.RecordedAt, d.RecordedByName, d.CreatedAt, d.DisplayName, d.ContentType, d.SizeBytes);
}

public sealed class UploadIpdDocumentHandler(
    IIpdClinicalWriteGuard writeGuard,
    IIpdEntryRepository<IpdDocument> repository,
    IBlobStorageService blobStorage,
    IClinicStaffNameResolver staffNameResolver,
    ILogger<UploadIpdDocumentHandler> logger)
    : IRequestHandler<UploadIpdDocumentCommand, IpdDocumentDto>
{
    public const string SignatureMismatchMessage = "The file's contents do not match its type — upload a real PDF, JPG or PNG.";

    public async Task<IpdDocumentDto> Handle(UploadIpdDocumentCommand request, CancellationToken cancellationToken)
    {
        // Documents stay uploadable after the record is finalized (outside reports arrive late, D6).
        var registration = await writeGuard.EnsureWritableAsync(
            request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Document, cancellationToken);
        var recordedAt = IpdEntryRules.ValidRecordedAt(request.RecordedAt, registration);

        // Buffer (≤ 10 MB, enforced by the validator) so the signature can be checked before anything is stored.
        await using var buffer = new MemoryStream();
        await request.Content.CopyToAsync(buffer, cancellationToken);
        if (buffer.Length == 0 || buffer.Length > IpdDocument.MaxSizeBytes)
            throw new DomainValidationException("The file must be between 1 byte and 10 MB.");
        if (!IpdDocumentFileRules.HasMatchingSignature(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 16)), request.ContentType))
            throw new DomainValidationException(SignatureMismatchMessage);

        var documentId = Guid.NewGuid();
        var blobPath = IpdDocument.BuildBlobPath(request.ApplicationId, registration.Id, documentId,
            IpdDocumentFileRules.ExtensionOf(request.FileName)!);

        buffer.Position = 0;
        // The returned SAS URL is deliberately discarded (D9) — only the path is stored.
        await blobStorage.UploadAsync(buffer, blobPath, request.ContentType, cancellationToken);

        var author = await staffNameResolver.GetDisplayNameAsync(request.ApplicationId, request.UserId, cancellationToken);
        var document = IpdDocument.Create(documentId, request.ApplicationId, registration.Id, recordedAt, request.UserId, author,
            request.DisplayName, Path.GetFileName(request.FileName), request.ContentType, buffer.Length, blobPath);

        var saved = false;
        try
        {
            await repository.AddAsync(document, cancellationToken);
            await repository.SaveChangesAsync(cancellationToken);
            saved = true;
        }
        finally
        {
            // Don't leave an orphaned blob behind when the row could not be saved (the original
            // exception still propagates to the middleware).
            if (!saved)
            {
                await blobStorage.DeleteAsync(blobPath, CancellationToken.None);
                logger.LogWarning("IPD document upload rolled back for document {DocumentId} (application {ApplicationId}).", documentId, request.ApplicationId);
            }
        }

        return IpdDocumentTranslator.ToDto(document);
    }
}

/// <summary>Soft delete (the blob is kept, D9). Uses the Document edit window: allowed after finalize, not when cancelled.</summary>
public sealed class DeleteIpdDocumentHandler(IIpdClinicalWriteGuard writeGuard, IIpdEntryRepository<IpdDocument> repository)
    : IRequestHandler<DeleteIpdDocumentCommand>
{
    public async Task Handle(DeleteIpdDocumentCommand request, CancellationToken cancellationToken)
    {
        var registration = await writeGuard.EnsureWritableAsync(
            request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Document, cancellationToken);
        var document = await repository.GetForRegistrationAsync(request.NoteId, registration.Id, request.ApplicationId, cancellationToken)
            ?? throw new NotFoundException(nameof(IpdDocument), request.NoteId);

        document.MarkDeleted(request.UserId);
        await repository.SaveChangesAsync(cancellationToken);
    }
}

public sealed class GetIpdDocumentsHandler(IIpdEntryRepository<IpdDocument> repository, IIpdAdmissionReadGuard readGuard)
    : IpdEntryListHandlerBase<GetIpdDocumentsQuery, IpdDocument, IpdDocumentDto>(repository, readGuard)
{
    protected override IpdDocumentDto Map(IpdDocument entry) => IpdDocumentTranslator.ToDto(entry);
}

/// <summary>D9: streams a document only after the clinic/admission check — the blob is never exposed by URL.</summary>
public sealed class GetIpdDocumentContentHandler(
    IIpdEntryRepository<IpdDocument> repository,
    IBlobStorageService blobStorage,
    IApplicationAccessValidator accessValidator)
    : IRequestHandler<GetIpdDocumentContentQuery, IpdDocumentContent>
{
    public async Task<IpdDocumentContent> Handle(GetIpdDocumentContentQuery request, CancellationToken cancellationToken)
    {
        if (!accessValidator.CanAccess(request.ApplicationId))
            throw new UnauthorizedAccessException("Access denied.");

        var document = await repository.GetForRegistrationAsync(request.DocumentId, request.IpdRegistrationId, request.ApplicationId, cancellationToken)
            ?? throw new NotFoundException(nameof(IpdDocument), request.DocumentId);

        // Defence in depth: the stored path must sit under this clinic's own prefix.
        if (!document.BlobPath.StartsWith($"ipd/{request.ApplicationId}/", StringComparison.OrdinalIgnoreCase))
            throw new NotFoundException(nameof(IpdDocument), request.DocumentId);

        var blob = await blobStorage.OpenReadAsync(document.BlobPath, cancellationToken)
            ?? throw new NotFoundException(nameof(IpdDocument), request.DocumentId);

        var extension = IpdDocumentFileRules.ExtensionOf(document.OriginalFileName) ?? string.Empty;
        return new IpdDocumentContent(blob.Content, document.ContentType, document.DisplayName + extension);
    }
}

// ── Validators ─────────────────────────────────────────────────────────────────

public sealed class UploadIpdDocumentCommandValidator : AbstractValidator<UploadIpdDocumentCommand>
{
    public UploadIpdDocumentCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Content).NotNull();
        RuleFor(x => x.SizeBytes)
            .InclusiveBetween(1, IpdDocument.MaxSizeBytes).WithMessage("The file must be between 1 byte and 10 MB.");
        RuleFor(x => x.FileName)
            .NotEmpty()
            .MaximumLength(IpdDocumentFileRules.FileNameMaxLength)
            .Must(n => n.IndexOfAny(Path.GetInvalidFileNameChars().Concat(['/', '\\']).ToArray()) < 0)
                .WithMessage("The file name is not valid.");
        RuleFor(x => x)
            .Must(x => IpdDocumentFileRules.IsAllowed(x.FileName, x.ContentType))
            .WithMessage("Only PDF, JPG and PNG files can be uploaded.");
        RuleFor(x => x.DisplayName)
            .NotEmpty()
            .MaximumLength(IpdDocumentFileRules.DisplayNameMaxLength)
            .Must(SafeTextValidationRules.IsSafeText).WithMessage("The document name contains characters that are not allowed.");
        RuleFor(x => x.RecordedAt).NotEmpty();
    }
}

public sealed class DeleteIpdDocumentCommandValidator : TenantCore.Application.Features.IpdNotes.Validators.IpdEntryDeleteCommandValidatorBase<DeleteIpdDocumentCommand>;

public sealed class GetIpdDocumentsQueryValidator : TenantCore.Application.Features.IpdNotes.Validators.IpdEntryListQueryValidatorBase<GetIpdDocumentsQuery>;

public sealed class GetIpdDocumentContentQueryValidator : AbstractValidator<GetIpdDocumentContentQuery>
{
    public GetIpdDocumentContentQueryValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty();
        RuleFor(x => x.DocumentId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty();
    }
}

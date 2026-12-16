using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdClinicalRecords.Services;
using TenantCore.Application.Features.IpdDocuments;
using TenantCore.Application.Services;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Exceptions;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Enums;
using static TenantCore.Application.Tests.Features.IpdClinicalRecords.IpdClinicalTestData;

namespace TenantCore.Application.Tests.Features.IpdDocuments;

public class IpdDocumentHandlerTests
{
    private static readonly byte[] PdfBytes = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37, 0x0A];   // "%PDF-1.7\n"
    private static readonly byte[] PngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00];
    private static readonly byte[] ExeBytes = [0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00];                     // "MZ…"

    private readonly Mock<IIpdClinicalWriteGuard> _guard = new();
    private readonly Mock<IIpdEntryRepository<IpdDocument>> _repo = new();
    private readonly Mock<IBlobStorageService> _blob = new();
    private readonly Mock<IClinicStaffNameResolver> _names = new();
    private readonly Guid _appId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly IpdRegistration _registration;

    public IpdDocumentHandlerTests()
    {
        _registration = NewRegistration(_appId);
        typeof(IpdRegistration).GetProperty(nameof(IpdRegistration.AdmissionDate))!.SetValue(_registration, DateTime.UtcNow.AddDays(-1));
        _guard.Setup(g => g.EnsureWritableAsync(_registration.Id, _appId, IpdClinicalWriteKind.Document, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_registration);
        _blob.Setup(b => b.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("https://storage.example/sas-url-that-must-not-be-stored");
        _names.Setup(n => n.GetDisplayNameAsync(_appId, _userId, It.IsAny<CancellationToken>())).ReturnsAsync("Reception Desk");
    }

    private UploadIpdDocumentHandler CreateUpload() =>
        new(_guard.Object, _repo.Object, _blob.Object, _names.Object, NullLogger<UploadIpdDocumentHandler>.Instance);

    private UploadIpdDocumentCommand Upload(byte[] bytes, string fileName = "USG Sita Devi.pdf", string contentType = "application/pdf") =>
        new(_registration.Id, _appId, _userId, new MemoryStream(bytes), fileName, contentType, bytes.Length, "USG report", DateTime.UtcNow);

    [Fact]
    public async Task Upload_StoresOnlyTheClinicScopedPath_NeverTheSasUrl_D9()
    {
        IpdDocument? added = null;
        _repo.Setup(r => r.AddAsync(It.IsAny<IpdDocument>(), It.IsAny<CancellationToken>()))
            .Callback<IpdDocument, CancellationToken>((d, _) => added = d);

        var dto = await CreateUpload().Handle(Upload(PdfBytes), CancellationToken.None);

        added!.BlobPath.Should().Be($"ipd/{_appId}/{_registration.Id}/{added.Id}.pdf");
        added.BlobPath.Should().NotContain("sas");
        added.ApplicationId.Should().Be(_appId);
        added.SizeBytes.Should().Be(PdfBytes.Length);
        added.RecordedByName.Should().Be("Reception Desk");
        dto.DisplayName.Should().Be("USG report");
        _blob.Verify(b => b.UploadAsync(It.IsAny<Stream>(), added.BlobPath, "application/pdf", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Upload_PngIsAccepted()
    {
        await CreateUpload().Handle(Upload(PngBytes, "scan.png", "image/png"), CancellationToken.None);

        _repo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Upload_RenamedExecutable_IsRefusedBeforeAnythingIsStored()
    {
        var act = () => CreateUpload().Handle(Upload(ExeBytes, "report.pdf", "application/pdf"), CancellationToken.None);

        await act.Should().ThrowAsync<DomainValidationException>();
        _blob.Verify(b => b.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Upload_DatabaseSaveFails_TheBlobIsRemovedAgain()
    {
        _repo.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("db down"));

        var act = () => CreateUpload().Handle(Upload(PdfBytes), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
        _blob.Verify(b => b.DeleteAsync(It.Is<string>(p => p.StartsWith($"ipd/{_appId}/")), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void UploadLogContext_NeverContainsTheFileName()
        => Upload(PdfBytes).ActionLogContext.Should().NotContain("Sita");

    [Fact]
    public async Task Delete_IsSoft_AndUsesTheDocumentEditWindow()
    {
        var doc = IpdDocument.Create(Guid.NewGuid(), _appId, _registration.Id, DateTime.UtcNow, _userId, "x", "USG", "u.pdf", "application/pdf", 10,
            IpdDocument.BuildBlobPath(_appId, _registration.Id, Guid.NewGuid(), ".pdf"));
        _repo.Setup(r => r.GetForRegistrationAsync(doc.Id, _registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(doc);

        await new DeleteIpdDocumentHandler(_guard.Object, _repo.Object).Handle(
            new DeleteIpdDocumentCommand(_registration.Id, doc.Id, _appId, _userId), CancellationToken.None);

        doc.IsDeleted.Should().BeTrue();
        _blob.VerifyNoOtherCalls();   // the file is kept
        _guard.Verify(g => g.EnsureWritableAsync(_registration.Id, _appId, IpdClinicalWriteKind.Document, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Download_StreamsTheBlob_WithAFriendlyFileName()
    {
        var access = new Mock<IApplicationAccessValidator>();
        access.Setup(a => a.CanAccess(_appId)).Returns(true);
        var doc = IpdDocument.Create(Guid.NewGuid(), _appId, _registration.Id, DateTime.UtcNow, _userId, "x", "USG report", "USG Sita.pdf", "application/pdf", 10,
            IpdDocument.BuildBlobPath(_appId, _registration.Id, Guid.NewGuid(), ".pdf"));
        _repo.Setup(r => r.GetForRegistrationAsync(doc.Id, _registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(doc);
        _blob.Setup(b => b.OpenReadAsync(doc.BlobPath, It.IsAny<CancellationToken>())).ReturnsAsync(new BlobDownload(new MemoryStream(PdfBytes), "application/pdf"));

        var content = await new GetIpdDocumentContentHandler(_repo.Object, _blob.Object, access.Object).Handle(
            new GetIpdDocumentContentQuery(_registration.Id, doc.Id, _appId), CancellationToken.None);

        content.DownloadFileName.Should().Be("USG report.pdf");
        content.ContentType.Should().Be("application/pdf");
    }

    [Fact]
    public async Task Download_PathOutsideTheClinicsPrefix_IsNotFound()
    {
        var access = new Mock<IApplicationAccessValidator>();
        access.Setup(a => a.CanAccess(_appId)).Returns(true);
        var tampered = IpdDocument.Create(Guid.NewGuid(), _appId, _registration.Id, DateTime.UtcNow, _userId, "x", "USG", "u.pdf", "application/pdf", 10,
            $"ipd/{Guid.NewGuid()}/{_registration.Id}/x.pdf");
        _repo.Setup(r => r.GetForRegistrationAsync(tampered.Id, _registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(tampered);

        var act = () => new GetIpdDocumentContentHandler(_repo.Object, _blob.Object, access.Object).Handle(
            new GetIpdDocumentContentQuery(_registration.Id, tampered.Id, _appId), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        _blob.Verify(b => b.OpenReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Download_DocumentOfAnotherAdmissionOrClinic_IsNotFound()
    {
        var access = new Mock<IApplicationAccessValidator>();
        access.Setup(a => a.CanAccess(_appId)).Returns(true);
        _repo.Setup(r => r.GetForRegistrationAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), _appId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IpdDocument?)null);

        var act = () => new GetIpdDocumentContentHandler(_repo.Object, _blob.Object, access.Object).Handle(
            new GetIpdDocumentContentQuery(Guid.NewGuid(), Guid.NewGuid(), _appId), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }
}

public class IpdDocumentValidatorTests
{
    private readonly UploadIpdDocumentCommandValidator _validator = new();

    private static UploadIpdDocumentCommand C(string fileName = "report.pdf", string contentType = "application/pdf",
        long size = 1024, string displayName = "USG report") =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Stream.Null, fileName, contentType, size, displayName, DateTime.UtcNow);

    [Theory]
    [InlineData("report.pdf", "application/pdf", true)]
    [InlineData("scan.JPG", "image/jpeg", true)]
    [InlineData("scan.jpeg", "image/jpeg", true)]
    [InlineData("scan.png", "image/png", true)]
    [InlineData("report.pdf", "image/png", false)]       // type does not match extension
    [InlineData("tool.exe", "application/octet-stream", false)]
    [InlineData("page.html", "text/html", false)]
    [InlineData("report", "application/pdf", false)]
    public void FileType(string fileName, string contentType, bool valid)
        => _validator.Validate(C(fileName, contentType)).IsValid.Should().Be(valid);

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(10 * 1024 * 1024, true)]
    [InlineData(10 * 1024 * 1024 + 1, false)]
    public void Size(long size, bool valid) => _validator.Validate(C(size: size)).IsValid.Should().Be(valid);

    [Theory]
    [InlineData("..\\..\\boot.pdf")]
    [InlineData("a/b.pdf")]
    public void PathLikeFileNames_Fail(string fileName) => _validator.Validate(C(fileName)).IsValid.Should().BeFalse();

    [Theory]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("")]
    public void UnsafeOrMissingDisplayName_Fails(string name) => _validator.Validate(C(displayName: name)).IsValid.Should().BeFalse();
}

using FluentAssertions;
using Moq;
using TenantCore.Application.Common;
using TenantCore.Application.Features.HistoryLookupItems.Commands;
using TenantCore.Application.Features.HistoryLookupItems.Handlers;
using TenantCore.Application.Features.HistoryLookupItems.Validators;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Exceptions;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Enums;

namespace TenantCore.Application.Tests.Features.HistoryLookupItems;

public class DeleteHistoryLookupItemHandlerTests
{
    private readonly Mock<IHistoryLookupItemRepository> _repository = new();
    private readonly Mock<IApplicationAccessValidator> _access = new();
    private readonly Guid _appId = Guid.NewGuid();

    public DeleteHistoryLookupItemHandlerTests() => _access.Setup(a => a.CanAccess(It.IsAny<Guid>())).Returns(true);

    private DeleteHistoryLookupItemHandler CreateHandler() => new(_repository.Object, _access.Object);

    [Fact]
    public async Task ClinicOwnedItem_IsDeleted()
    {
        var item = HistoryLookupItem.CreateForClinic(_appId, HistoryItemType.Sister, "Sr. Mary");
        _repository.Setup(r => r.GetClinicOwnedAsync(item.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(item);

        await CreateHandler().Handle(new DeleteHistoryLookupItemCommand(item.Id, _appId), CancellationToken.None);

        _repository.Verify(r => r.Delete(item), Times.Once);
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GlobalDefaultOrOtherClinicsItem_ThrowsNotFound_AndDeletesNothing()
    {
        _repository.Setup(r => r.GetClinicOwnedAsync(It.IsAny<Guid>(), _appId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((HistoryLookupItem?)null);

        var act = () => CreateHandler().Handle(new DeleteHistoryLookupItemCommand(Guid.NewGuid(), _appId), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        _repository.Verify(r => r.Delete(It.IsAny<HistoryLookupItem>()), Times.Never);
    }
}

public class AddHistoryLookupItemCommandValidatorTests
{
    private readonly AddHistoryLookupItemCommandValidator _validator = new();

    private static AddHistoryLookupItemCommand Command(string value, HistoryItemType type = HistoryItemType.Investigation) =>
        new(Guid.NewGuid(), type, value);

    [Theory]
    [InlineData("Hb")]           // 2 chars — rejected before ipd-clinical-flow D8
    [InlineData("BP")]
    [InlineData("Urine Culture & Sensitivity")]
    public void ShortAndPunctuatedClinicalValues_Pass(string value)
        => _validator.Validate(Command(value)).IsValid.Should().BeTrue();

    [Theory]
    [InlineData("H")]
    [InlineData("  H  ")]
    public void OneCharacter_Fails(string value) => _validator.Validate(Command(value)).IsValid.Should().BeFalse();

    [Fact]
    public void Length_AtLimitPasses_OverLimitFails()
    {
        _validator.Validate(Command(new string('a', 256))).IsValid.Should().BeTrue();
        _validator.Validate(Command(new string('a', 257))).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("javascript:alert(1)")]
    [InlineData("<img src=x onerror=alert(1)>")]
    [InlineData("See http://example.com")]
    [InlineData("<b>x</b>")]                // DEF-IPDC-08: plain tags were accepted and saved
    [InlineData("<i>Hb</i>")]
    [InlineData("<!-- note -->")]
    public void UnsafeValue_Fails(string value) => _validator.Validate(Command(value)).IsValid.Should().BeFalse();

    [Theory]
    [InlineData("SpO2 < 90")]               // clinical comparisons must still be allowed
    [InlineData("Temp > 100 F")]
    [InlineData("Hb <7 g/dL")]
    public void ClinicalComparison_Passes(string value) => _validator.Validate(Command(value)).IsValid.Should().BeTrue();

    [Fact]
    public void NewIpdTypes_AreAccepted()
        => _validator.Validate(Command("Sr. Mary", HistoryItemType.Sister)).IsValid.Should().BeTrue();

    [Fact]
    public void UndefinedType_Fails()
        => _validator.Validate(Command("Value", (HistoryItemType)999)).IsValid.Should().BeFalse();
}

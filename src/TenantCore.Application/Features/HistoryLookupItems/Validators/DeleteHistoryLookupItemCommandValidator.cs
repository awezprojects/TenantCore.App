using FluentValidation;
using TenantCore.Application.Features.HistoryLookupItems.Commands;

namespace TenantCore.Application.Features.HistoryLookupItems.Validators;

public sealed class DeleteHistoryLookupItemCommandValidator : AbstractValidator<DeleteHistoryLookupItemCommand>
{
    public DeleteHistoryLookupItemCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty();
    }
}

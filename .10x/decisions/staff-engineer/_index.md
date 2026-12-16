# Staff Engineer — index

[DISCOVERED] Conventions:
- Entities use private setters and static factories.
- DTOs are positional `sealed record`s, in subfolders for large areas.
- `NotFoundException` maps to 404, `DomainValidationException` to 400, `InvalidOperationException` to 409.
- Validators use the `Application/Common` helpers.
- Tests use xUnit, Moq and FluentAssertions, under `Features/{Area}/{Handlers|Validators|Translators}`.

Active features: [ipd-clinical-flow](ipd-clinical-flow.md)

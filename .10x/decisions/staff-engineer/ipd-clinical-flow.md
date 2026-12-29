# Staff Engineer — ipd-clinical-flow

- **Tenant reads filter on `request.ApplicationId`**, unlike the older GetByIdAsync-then-CanAccess pattern. A record from another clinic simply returns 404.
- **`ApplicationId` is on every table** as the leading index column (D12). Child rows copy it from their parent.
- **Never log** clinical values, names, MCTS numbers or file names. Only identifiers go in `IActionLogContext`.
- **Validation helpers:**
  - Clinical text and names that carry titles (Dr., Sr.) use `HtmlSanitizationRules`.
  - Plain person names use `NameValidationRules`.
  - MCTS numbers use `NumericValidationRules.IsDigitsOnly`.
- **New pattern:** the open-generic `IIpdEntryRepository<>` DI registration (D2).

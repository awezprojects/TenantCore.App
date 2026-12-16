# Senior Engineer — ipd-clinical-flow

Tricky parts:
- **RowVersion round-trip on the record.** Set EF's OriginalValue from the request, and map `DbUpdateConcurrencyException` to `InvalidOperationException` (409).
- **The hand-written guarded seed in the migration.** Use `NOT EXISTS` with a case-insensitive comparison.
- **The card section order.** Keep it in one translator.
- **The certificate counter.** Stage it in the same SaveChanges as the baby record.
- **The open-generic repository.** Child includes go through an overridable hook.

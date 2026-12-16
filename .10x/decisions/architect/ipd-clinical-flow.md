# Architect — ipd-clinical-flow

See ADR-001 and `plan/ipd-clinical-flow/DECISIONS.md` (D1–D12).

**Components**
- Feature areas: IpdClinicalRecords, IpdNotes, IpdBabies, IpdDocuments, IpdClinicalReports.
- `IIpdClinicalWriteGuard` holds the single edit-window rule.
- `IpdEntryBase` with an open-generic repository.
- Typed clients and an IPD Clinical page with tabs.

**Boundaries**
- App only. Clinic letterhead data stays client-side (D1).

**Failure modes**
- A concurrent record save returns 409 (D10).
- A certificate-number race is caught by the unique index and returns 409 (D7).
- Writing to a finalized or cancelled admission returns 409 (D6).

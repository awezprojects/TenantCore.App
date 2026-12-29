# ADR-001: IPD Clinical Flow architecture

**Status:** Accepted
**Date:** 2026-11-21
**Feature:** ipd-clinical-flow
**Author:** 10x-Team (Architect + Staff Engineer)

## Context
A gynae/obstetrics clinic needs the clinical half of an IPD stay on top of the existing `IpdRegistration`: a clinical record, dated notes, baby records, a discharge card, a birth certificate and registers. Constraints:
- Clean Architecture with CQRS (MediatR).
- Every tenant row carries `ApplicationId`.
- Logging is mandatory (ADR-011).
- No changes to Auth or Admin.
- Cost-conscious fetching (workspace rule 7).

## Decision
The full records are in `plan/ipd-clinical-flow/DECISIONS.md`. In summary:
- **D1:** Blazor print pages, not server QuestPDF.
- **D2:** a typed table per note type, an unmapped `IpdEntryBase` and an open-generic `IIpdEntryRepository<T>`.
- **D3:** clinical-record items are child rows keyed by `HistoryItemType`.
- **D4:** new `RequireNursing` and `RequireIpdCareTeam` policies; `ClinicStaffRoles` is unchanged.
- **D5:** registers at `api/ipd-clinical-reports`, outside the billing-gated prefix.
- **D6:** the edit window, finalize-after-discharge, addenda, and soft delete only.
- **D7:** a per-clinic, per-year birth-certificate counter.
- **D8:** guarded seed, with a minimum length of 2.
- **D9:** private blob path with streamed download.
- **D10:** RowVersion round-trip on the record.
- **D11:** pregnancy-tenure prefill and close.
- **D12:** `ApplicationId` on every table, child rows included.

## Alternatives Considered
| Alternative | Pros | Cons | Why Not |
|---|---|---|---|
| Server-side QuestPDF (the spec) | Real PDF files | No letterhead today, a call to Auth per print, pre-printed paper unsupported | Deferred to an optional later phase (D1) |
| A single JSON-payload notes table | Few files | No typed charts or trends, a validator full of switches | Rejected (D2) |
| Add Nurse to `ClinicStaffRoles` | One line | Silently grants discharge, reports and OPD status | Rejected (D4) |
| Child rows scoped only through the parent | Smaller rows | Per-clinic queries need joins | Rejected by the user (D12) |

## Consequences
### Positive
- Follows existing patterns. Nothing in Auth or Admin changes.
- Clinical data is clinic-separable on every row.
### Negative
- About 370 files. One new pattern: the open-generic repository.
### Risks
- The hand-written seed migration (R4) and review fatigue (R3). Both are mitigated by phase gates.

## Dependencies
- Existing `IpdRegistration`, `HistoryLookupItem`, `PregnancyTenure`, `DoctorProfile` and `Medicine`.
- This constrains a future QuestPDF renderer to reuse `IpdDischargeCardDto`.

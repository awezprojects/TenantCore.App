# SDE — ipd-clinical-flow

## What was built (all five phases, 2026-11-21)

| Phase | Backend | Client |
|---|---|---|
| 1a | Clinical record (save with RowVersion, finalize, addenda); discharge card query (print order in one translator); admission register; lookup delete; `RequireNursing` / `RequireIpdCareTeam`; write guard; staff-name resolver | `/ipd/register`, `/ipd/{id}/clinical` (Record and Discharge Card tabs), `/ipd/discharge-card-print`, `/settings/clinical-lists`, a Nurse nav block, a "Clinical" button on the IPD list |
| 1b | `IpdEntryBase` with the open-generic repository; progress, nurse, temperature and monitoring notes | Notes tab with 4 panels (trend charts reuse `VitalTrendChart`) |
| 2 | Babies (order never reused, closes the tenure on the first baby), birth certificate (counter, idempotent issue, void), delivery card, deliveries register | Babies tab, `/ipd/birth-certificate-print`, `/ipd/registers` (4 tabs from one fetch) |
| 3a | PV, drug chart (Medicine master first, foreign-clinic medicine refused), lab result sets, procedures | 4 more panels |
| 3b | Documents (signature-checked, blob path only, streamed download), discharge pack (composed from the list queries), pack defaults, investigations on the card | Documents panel, Print tab, `/ipd/discharge-pack-print` |

## Deviations from the plan

See `plan/ipd-clinical-flow/PLAN.md` → Execution Record. The main ones are D13 (author names from the Auth staff directory), grouped DTO/handler files, and the treating doctor copied from the admission.

## Tech debt created

- `ClinicLetterhead.razor` copies the header markup of `PrescriptionPrint.razor`, which was left untouched (R9).
- The print pages use the existing `eval` technique to set `@page` margins, copied from `PrescriptionPrint`. The values are server ints.
- There are no bUnit tests for the new Blazor pages (the repo has no bUnit setup for pages).
- An admission register row has no baby count.

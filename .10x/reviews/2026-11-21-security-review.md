# Security Review — ipd-clinical-flow (2026-11-21)

**Method:** a manual review against ADR-010 and workspace rule 8, covering every new controller, handler, repository, validator and log context. This is not the full `/feature-security-analysis` workflow; run that before merging.

**Result:** no Critical or High findings. Two Medium items are accepted by design and need sign-off.

## Checks performed

| Check | Result |
|---|---|
| Every new action has an explicit `[Authorize(Policy=…)]` | ✅ All 50 actions across the 6 new controllers; `ObstetricController` and the settings endpoints too |
| `ApplicationId` is never taken from a request body | ✅ Only from `GetApplicationId()` |
| Cross-tenant isolation | ✅ Every repository read filters on `ApplicationId`. Entry reads also filter on the admission, so an id from admission A cannot be edited through admission B. Every child table carries its own `ApplicationId` (D12). The deliveries join filters both sides. |
| Record-scoped role gap (the `HasRole` comment in `IApplicationAccessValidator`) | ✅ Closed by design: records are loaded filtered by the header clinic, which the policy already checked, so another clinic's record is a 404 rather than a mutation |
| Input validation (ADR-010 §3) | ✅ Every string uses the shared helpers. Clinical text uses HtmlSanitization, because SafeText rejects `&`, `%` and `:`. MCTS is digits only. Enums use `IsInEnum`. Validation messages never echo the entered value. |
| Logging (rule 8) | ✅ Every write is a `…Command` with identifiers-only `IActionLogContext`. No note text, values, names, MCTS numbers, file names or void reasons are logged. No `ISkipActionLog`. |
| Files (D9) | ✅ PDF/JPG/PNG only, at most 10 MB (`RequestSizeLimit` too), magic bytes checked, file names cannot carry a path, only the blob path is stored (the SAS URL is discarded), downloads are streamed after the clinic check plus a defence-in-depth path-prefix check |
| `MarkupString` | ✅ None added |
| Concurrency | ✅ The record uses a RowVersion round-trip (409). The certificate counter has a rowversion, and the unique filtered index is the backstop; both conflicts map to 409. |
| Destructive actions confirm first in the UI | ✅ Every delete and void goes through `ConfirmDialog` or a typed-reason modal |

## Findings

| ID | Severity | Finding | Disposition |
|---|---|---|---|
| S-1 | Medium (by design) | Deletes of notes, babies and documents are allowed at the writer's own policy, not `RequireClinicAdmin` as the ADR-010 checklist says | **Accepted (D6), sign-off needed.** All are soft deletes: the row is kept, the action is logged, and nothing is destroyed |
| S-2 | Medium (by design) | Registers return mothers' phone numbers and addresses to Receptionist and Nurse (`RequireIpdCareTeam`) | **Accepted.** Spec §7 requires these columns. The data never goes into logs |
| S-3 | Low | `api/obstetric/history-lookup` GET now allows Nurse and Receptionist, and POST allows Nurse | Values are clinic-scoped (`CreateForClinic`) and sanitized. Delete stays Clinic Admin only, for clinic-owned rows |
| S-4 | Low | Uploads are buffered in memory (at most 10 MB per request) to check the signature | Bounded by `RequestSizeLimit`. Revisit if concurrent upload volume grows |
| S-5 | Low | The author name falls back to "Clinic staff" when Auth is unreachable | The audit `RecordedByUserId` comes from the JWT and is always correct; only the display snapshot degrades |
| S-6 | Info | The print pages reuse `PrescriptionPrint`'s `eval` call to set `@page` margins | The values are server-provided ints, so no injection path exists. A future clean-up could use a JS helper |
| S-7 | Info, pre-existing | `AzureBlobStorageService.UploadAsync` still returns 10-year SAS URLs to other callers (patient photos) | Not changed here; IPD documents ignore the URL. Worth a separate fix |
| S-8 | Info, pre-existing | `PatientsController.UploadPhoto` validates inside the controller | Not touched; the new upload endpoint does not copy this |

## Recommended before merge

1. Run `/feature-security-analysis ipd-clinical-flow` (the full workflow) and record `plan/ipd-clinical-flow/SECURITY.md`.
2. Confirm S-1 and S-2 with the product owner.

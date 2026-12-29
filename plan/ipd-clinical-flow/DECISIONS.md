# Architecture Decisions: IPD Clinical Flow

**Feature:** `ipd-clinical-flow` (see [PLAN.md](PLAN.md))
**Source spec:** `IPD_Nursing_Flow_Spec.md` (21 Nov 2026)
**Date:** 2026-11-21
**Status:** Proposed. Each decision below needs sign-off before Phase 1a is executed.
**Deciders:** Product owner (clinical workflow), TenantCore.App lead

These records explain where the plan follows the spec, where it departs from it, and why. Every departure comes from something found in the current code, not a matter of taste. The file and line evidence is cited in each record.

---

## D1. Print output: Blazor print pages, not server-side QuestPDF

**Status:** Proposed. This departs from spec §9.2 and §9.4.

### Context

The spec asks for QuestPDF endpoints (`…/discharge-card/pdf`, `…/certificate/pdf`, `…/discharge-pack/pdf`). In the code today:

- Every print a clinic actually uses is a Blazor print page opened with `window.open`: `PrescriptionPrint.razor`, `IpdFinalBillPrint.razor`, `IpdProvisionalBillPrint.razor`, `PrintConsentForm.razor`, `PrintFormC.razor`, `PrintFormI.razor`, `PrintUsgChart.razor` and `UsagePrint.razor`.
- The one QuestPDF generator, `Infrastructure/Services/PrescriptionPdfGenerator.cs`, only builds the attachment for the prescription email. Its header hard-codes the text "Your Clinic". It has no letterhead, no doctor registration number and no margins.
- The letterhead comes from the clinic's Application record, which lives in **TenantCore.Auth**. `PrescriptionPrint.razor` fetches it in the browser (`AppClient.GetApplicationByIdAsync`) together with `PrescriptionConfig`. That config has `HideClinicHeader` and four print margins, which clinics use for **pre-printed letterhead paper**.

### Options

| Dimension | A. Blazor print pages (recommended) | B. QuestPDF on the server (spec) | C. Both now |
|---|---|---|---|
| Complexity | Low. Copies an existing, proven pattern | Medium to high. Needs a new letterhead provider, margin and hidden-header support, and fonts | High |
| Letterhead | Reuses the client-side Auth Application data and `PrescriptionConfig` as they are | Each print makes a server→Auth call (`IAuthApplicationService.GetApplicationByIdAsync`) | Both |
| Pre-printed paper | Already handled | Must be rebuilt | Both |
| Output | Browser print or "Save as PDF" | A real PDF file to download, email or share on WhatsApp | Both |
| Team familiarity | High. There are eight such pages | Low. One email-only generator | — |

### Decision

Use **A** for every print in this feature. The page layout lives in one view component, `DischargeCardView.razor`. The Discharge Card tab's preview and the print page both use it, so they cannot drift apart.

Keep **B** as an optional later phase (Phase 4, not planned here), for when clinics want a file they can send. The card data is already assembled into one DTO on the server (`IpdDischargeCardDto`), so a QuestPDF renderer can be added later on top of the same query without changing anything else.

### Consequences

- This removes a whole class of work: fonts, margins, the letterhead provider, and a server call to Auth on every print.
- There is no server-side PDF to attach to an email. Nothing in the spec emails these documents.
- The birth certificate number must still be issued on the server (see D7). The print page calls an "issue" endpoint first and then renders.

---

## D2. Notes storage: one table per note type, a shared base class and one generic repository

**Status:** Proposed. This follows spec §9.1 and simplifies how it is built.

### Context

There are eight repeatable note types, and each has different fields. The temperature and monitoring charts are numeric series that get trended and printed as charts. Lab results are numeric values per test.

### Options

| Dimension | A. Typed table per note type (recommended) | B. One `IpdNote` table with a JSON payload |
|---|---|---|
| Querying and charts | Typed columns, so charting and trending are trivial | The JSON has to be parsed in memory and cannot be queried by value |
| Validation | One FluentValidation validator per type, following the repo pattern | One validator full of `switch (type)` branches |
| Files | Many, but mechanical | Few |
| Schema drift | EF migrations catch it | The JSON shape is a silent contract |

### Decision

Use **A**. To keep the volume down:

- Use an **unmapped abstract base class** `IpdEntryBase : AuditableEntity` (in Domain) that holds the shared columns: `ApplicationId`, `IpdRegistrationId`, `RecordedAt`, `RecordedByUserId`, `RecordedByName` and the soft-delete fields. EF maps each derived type to its own table and does no inheritance mapping.
- Use **one open-generic repository**, `IIpdEntryRepository<TEntry>` / `IpdEntryRepository<TEntry>`, registered once with `AddScoped(typeof(IIpdEntryRepository<>), typeof(IpdEntryRepository<>))`. This replaces eight interface-and-implementation pairs. It is the first open-generic registration in this repo, so the plan calls it out.
- Each type's Create and Update validators share their field rules through a `…FieldsValidator` and `Include()`, so the rules are written once.

### Consequences

- The plan adds about 11 Application files per note type. This is predictable, mechanical work.
- A temperature trend or a lab trend is a simple query.

---

## D3. Clinical record list fields: child rows keyed by `HistoryItemType`

**Status:** Proposed. This follows spec §9.1 and makes one change to it: the existing lookup enum is used as the section key, instead of a new enum.

### Context

The record has 14 list sections (History, Past history, … Advice on discharge). Each section is a list of values the doctor picks from a master list. `ObstetricPrescriptionData` stores similar lists as JSON blob columns. The `obstetric-history-print-control` plan then had to keep a backward-compatible reader for the old plain-string format.

### Decision

- `IpdClinicalRecordItem` stores one row per value (`Section`, `Value`, `SortOrder`). It is a child of the aggregate root `IpdClinicalRecord`.
- `Section` is typed as the existing **`HistoryItemType`** enum, so a section and its master list are the same key and no mapping layer is needed. The validator accepts only the 14 record sections. New enum values are appended starting at 10. The existing values 1–9 are never renumbered.
- `PUT clinical-record` saves the whole record and replaces all its items in a single `SaveChanges`.

### Consequences

- A diagnosis-wise register becomes a simple `GROUP BY` later.
- The enum now serves two roles, master-list type and record section. This is documented on the enum.

---

## D4. Nurse access: two new policies, and the existing role groups stay as they are

**Status:** Proposed. This answers spec §9.5, "Confirm whether TenantCore has a nurse role".

### Context

- **TenantCore.Auth already has the role.** `Nurse` is seeded per clinic in `Auth.Infrastructure/Migrations/20260106080050_SeedApplicationSpecificRoles.cs`. App's User Management dropdown lists roles from Auth, so a clinic admin can already invite a Nurse. **No Auth change is needed.**
- **TenantCore.App ignores the role.** `AppRoles.Nurse` exists in `Shared/Authorization/AuthorizationConstants.cs`, but it is in none of the role groups `ReceptionRoles`, `ClinicalRoles` or `ClinicStaffRoles`. A Nurse is therefore sent to the "Other" (reception) navigation panel by `ClinicLanding.razor`, and every reception action returns 403.
- `ClinicStaffRoles` already guards discharge, IPD reports and OPD status changes. Adding Nurse to it would quietly give nurses all of those.

### Decision

- Add two role groups. `AppRoles.NursingRoles` is Nurse, Doctor, Clinic Admin, Clinic Manager and System Admin. `AppRoles.IpdCareTeamRoles` is Nurse, Receptionist, Doctor, Clinic Admin, Clinic Manager and System Admin.
- Add two policies. `AuthPolicies.RequireNursing` covers writing nursing notes, vitals and the drug chart. `AuthPolicies.RequireIpdCareTeam` covers reading and printing anything IPD-clinical.
- Doctor-only writes use the existing `RequireClinical`. Voiding a certificate uses `RequireClinicAdmin`.
- Add `AuthStateService.IsNursing(appId)` and `IsIpdCareTeam(appId)` on the client, and a Nurse navigation block.

### Consequences

- No existing endpoint gets broader access, with one exception: the `api/obstetric/history-lookup` GET and POST. GET moves to `RequireIpdCareTeam` and POST to `RequireNursing`, because nurses must be able to pick and add sisters, drugs and baby-detail values.

---

## D5. Clinical registers: kept off the billing-gated route, and one fetch feeds three registers

**Status:** Proposed. This departs from the routes in spec §9.2.

### Context

`BillingFeatureGuardMiddleware.GuardedPathPrefixes` includes **`/api/ipd-reports`**. Any clinic with billing turned off gets 403 there. The spec's `GET /api/ipd-reports/admissions | deliveries | …` would therefore vanish for those clinics, even though the registers are clinical, not financial. The `IPD Reports` navigation item is also inside the billing-only block of `NavMenu.razor`.

Workspace rule 7 (cost-conscious fetching) also applies here.

### Decision

- Add a new controller, `IpdClinicalReportsController`, at **`api/ipd-clinical-reports`**, which is not a guarded prefix. It has two endpoints:
  - `admissions` returns admissions in a date range, or the patients currently admitted, optionally for one patient. This also serves "Patient IPD history".
  - `deliveries` returns one row per baby, with the mother's details, for a date range.
- The Registers page calls `deliveries` **once** per "Generate". The Delivered patients list, Births by gender and Deliveries by type are groupings done in the browser over that cached result. Printing is `window.print()` with print CSS, so it makes no second fetch.
- The page lives at `/ipd/registers`, outside the billing navigation block.

---

## D6. Edit window, finalizing and deletes

**Status:** Proposed. This makes spec §9.5 precise.

### Decision

| Admission state | Clinical record | Notes and babies | Addenda | Documents |
|---|---|---|---|---|
| Admitted | Writable | Writable | — | Writable |
| Discharged, record not finalized | Writable (late charting is normal) | Writable | — | Writable |
| Record finalized | **Locked (409)** | **Locked (409)** | Doctors can add | Writable (outside reports arrive late) |
| Cancelled | Read-only | Read-only | — | Read-only |

- **Finalizing requires the admission to be discharged** (`IpdStatus.Discharged`) and the record to have at least one Diagnosis item. A draft card can be printed at any time.
- **There is no un-finalize.** Corrections are made with append-only `IpdClinicalRecordAddendum` rows, which print after "Advice on discharge".
- **Every delete in this feature is a soft delete** (`IsDeleted`, `DeletedAt`, `DeletedByUserId`). The row is kept for medico-legal reasons and hidden from lists, cards, registers and the pack. Deletes are therefore allowed at the writer's own policy rather than `RequireClinicAdmin`. This is a deliberate exception to the ADR-010 checklist item "destructive ops ≥ RequireClinicAdmin", and the security review should confirm it.
- One rule is enforced in a single place: `IIpdClinicalWriteGuard` (an Application service), which every write handler calls.

---

## D7. Birth certificate numbering

**Status:** Proposed. This turns spec §6 ("certificate number issued per clinic and year") into concrete rules.

### Decision

- Add a new generic counter, `ClinicDocumentNumberCounter`, keyed by (`ApplicationId`, `DocumentType`, `Year`). Its first document type is `BirthCertificate`. It follows the same rule as `OpdRegistrationNumberCounter`: it is **never decremented**, so a number is never reused. It is staged on the parent handler's `SaveChanges`, so the number and the baby record commit together.
- The format is `BC-{yyyy}-{seq:D4}`, where the year is the **local year of issue**, using the same local-date convention as the IPD admission number (OBS-1).
- The number is **issued on the first print**. `POST …/babies/{babyId}/certificate` is idempotent: if the baby already has a number, it returns that number.
- A unique filtered index on `IpdBabyRecord(ApplicationId, CertificateNumber)` backs this up. A rare concurrent clash surfaces as the existing 2601/2627 → 409 mapping.
- Once a certificate is issued, the baby's sex, birth date-time and weight are **locked (409)**. A Clinic Admin can **void** the certificate with a typed reason. The voided number is action-logged, and the next print issues a new number.
- **No birth certificate is issued for a still birth.** A still birth (`ModeOfBirth.StillBirth`) returns 409 and is counted separately in the registers.
- The mother's age is required for issue. It is the record's `PatientAgeYears`, or else it is computed from the patient's date of birth. If neither exists the issue returns 409, because the certificate must state an age.

---

## D8. Seeding the master lists

**Status:** Proposed. This follows spec §12 and closes a defect the spec would otherwise hit.

### Context

The existing lookup seeds use `migrationBuilder.InsertData` (see `SeedType` in `20260905191529_AddDiagnosisHistoryItems.cs`). Several of the spec's seed values already exist as global rows, compared case-insensitively. Examples are `Urine Routine` under Investigation and `Not Significant` under Family History. The unique index on (`ApplicationId`, `Type`, `Value`) would then **fail the migration**.

Separately, `AddHistoryLookupItemCommandValidator` and `HistoryChipField.razor` require **at least 3 characters**. Common values such as `Hb`, `BP` and `RS` therefore cannot be added by typing.

### Decision

- Seed inside the Phase 1a migration, which runs once per environment, using guarded inserts. Each value is added only when no global row with the same `Type` and the same value (compared case-insensitively) exists. Deterministic GUIDs follow the existing prefix scheme. Re-running is harmless. This is the one place raw SQL in a migration is justified.
- Lower the minimum length from 3 to **2** in both the validator and the chip component. The same validator also gains `HasNoScriptInjection` and `HasNoLinks`, closing an existing ADR-010 §3 gap.
- Add `DELETE api/obstetric/history-lookup/{id}` (Clinic Admin, **clinic-owned rows only**, using the same guard as VitalPresets) and a `/settings/clinical-lists` page. Global defaults are read-only.

---

## D9. IPD documents: private blob path and authenticated download

**Status:** Proposed. This is Phase 3b.

### Context

`AzureBlobStorageService.UploadAsync` returns a **read SAS URL valid for 10 years**. That is acceptable for a patient photo. For discharge reports and scans it means a leaked link is permanent access.

### Decision

- Store only the **blob path** (`ipd/{applicationId}/{ipdRegistrationId}/{documentId}{ext}`) and never the SAS URL.
- Add `OpenReadAsync(blobPath)` to `IBlobStorageService` and stream the file through `GET …/documents/{documentId}/content`. That endpoint is tenant-checked and runs under `RequireIpdCareTeam`.
- Accept PDF, JPG and PNG up to 10 MB. Check the extension, the content type and the file signature (magic bytes). Never log file names, because they often contain patient names.

---

## D10. Optimistic concurrency on the clinical record

**Status:** Proposed. This is a new pattern in this repo.

### Context

Two doctors can have the same record open. Saving it replaces all of its items (D3), so without concurrency control the last save silently wipes the other doctor's edits. No DTO in the repo round-trips `RowVersion` today. The only `DbUpdateConcurrencyException` handling is in `ChargeUsageCommandHandler`.

### Decision

- `IpdClinicalRecordDto` carries `RowVersion` (base64). The save and finalize requests send it back.
- The handler sets EF's original value from the request. A mismatch, or a `DbUpdateConcurrencyException`, becomes `InvalidOperationException`, which returns 409 with "This record was changed by someone else — reload".
- Notes use last-write-wins, because each note usually has a single author.

---

## D11. Link to the existing pregnancy tenure

**Status:** Proposed.

### Context

`PregnancyTenure` already stores `Lmp`, `EddByLmp`, `EddByUsg` and `Status`/`Outcome` (`PregnancyOutcome.Delivered`) per patient. It feeds the "EDD Overdue" list. If a delivery does not close the tenure, the mother stays on the overdue list.

### Decision

- The template a new record opens with is prefilled with LMP, EDD by LMP and EDD by USG from the mother's **active tenure**, and the doctor can edit them. It is also prefilled with age from the patient's date of birth, the relative from `Patient.EmergencyContactName`, and the spec's defaults (family history "Not Significant", menstrual pattern "3-4 days / 30 days / regular").
- The command that saves the first baby has a flag, `ClosePregnancyTenure`, which is ticked by default in the UI. When the flag is set and the mother has an active tenure, the handler closes the tenure with `Outcome = Delivered` in the same `SaveChanges`.

---

## D12. `ApplicationId` on every table, including child rows

**Status:** Accepted on 2026-11-21, at the user's instruction ("add the application id to all the tables so that we can segregate the results").

### Context

The first draft scoped three child tables (`IpdClinicalRecordItem`, `IpdClinicalNoteItem`, `IpdProcedureRecordItem`) only through their parent. The user wants every row to be separable by clinic on its own, for reporting, exports, data checks and any future per-clinic data operation, without having to join to a parent.

### Decision

- **Every new table in this feature has a non-null `ApplicationId`**, child rows included. A child copies the value from its parent in the domain factory and is never given it from a request.
- **Every table has an index whose leading column is `ApplicationId`.**
- Every repository read filters on `ApplicationId` from the request, including reads of child rows.
- A domain invariant test checks that a child's `ApplicationId` always equals its parent's.

### Consequences

- Each child row costs 16 more bytes. That is negligible at clinic scale.
- A per-clinic count, export or purge needs no join.

---

## D13. Author names resolved on the server from the Auth staff directory

**Status:** Accepted on 2026-11-21, during Phase 1a. This replaces the plan's `GetCurrentUserDisplayName()` helper.

### Context

The plan expected the author name for every note, addendum and finalize to come from a JWT name claim. Auth's `JwtTokenService` issues **no name claim**: only `NameIdentifier`, `Email`, roles and `app_roles`. The client could send a name, but in a clinical record that name could be forged.

### Decision

`IClinicStaffNameResolver` (Application layer) looks up the JWT user id in the clinic's Auth staff directory (`IAuthApplicationService.GetClinicStaffDirectoryAsync`) and stores the full name with the row as a snapshot, so the name survives the user's later deactivation.

- The roster is fetched once per request (the service is Scoped).
- If Auth is unreachable or the user is not on the roster, the name falls back to "Clinic staff". The handler logs a warning with identifiers only.
- The lookup never fails the write. Losing a clinical note over a display name would be worse.

### Consequences

- Each clinical write makes one outbound Auth call. These writes are human-paced, so the cost is negligible.
- `ClinicControllerBase` is not modified.

---

## Open questions (product answers needed; the defaults shown are what the plan builds)

| # | Question | Default in the plan |
|---|---|---|
| Q1 | Which notes print with the discharge pack by default (spec §11 "still open")? | The spec's suggestion: Card, doctor's notes, investigations and procedures are ticked. Nurse notes, temperature, monitoring and drug chart are off. Each clinic can change this with `ClinicFeatureFlags.DischargePackDefaultSections` (Phase 3b). |
| Q2 | Temperature unit? | °F, range 90–110. Indian clinic practice. |
| Q3 | Should a procedure record trigger PAYG `BillingItem.OtSurgery` metering? That item has a rate but no trigger today. | **No.** Metering is a billing decision and stays out of this feature. |
| Q4 | Should "Deliveries by type" count babies or deliveries (twins)? | Both columns: births (per baby) and deliveries (distinct admissions). |
| Q5 | Should card or certificate prints and document downloads be audit-logged? | Only certificate **issue** and **void** are logged, because they are commands. Prints and downloads are not. |
| Q6 | The gynae seed values are global, so every clinic sees them, including non-gynae clinics. | Accept this, as the existing seeds already do. Per-speciality seeds are future work. |

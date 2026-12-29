# Feature Plan: IPD Clinical Flow (Notes, Discharge Card, Baby Records, Birth Certificate)

**Repo:** TenantCore.App
**Date:** 2026-11-21
**Domain area:** IPD (clinical side). Admission, beds and billing already exist and are not changed here.
**Status:** Approved on 2026-11-21 for execution, with the defaults D1–D11 and Q1–Q6 accepted as written, and D12 added: `ApplicationId` on every table, child rows included. See [DECISIONS.md](DECISIONS.md).
**Source spec:** `IPD_Nursing_Flow_Spec.md` (21 Nov 2026). NewNursing is a design reference only: no code or data is copied from it.

---

## Overview

This feature adds the clinical half of an IPD stay for a gynaecology and obstetrics clinic. On top of the existing `IpdRegistration`, it adds:

- A **clinical record** for each admission: history, LMP and EDD, examination, and the discharge fields.
- **Dated notes** during the stay: progress, PV, nursing, temperature, monitoring, drug chart, lab values and procedures.
- **Uploaded documents**.
- **One baby record per baby**.
- Three printouts: a **discharge card** (normal or delivery), a **birth certificate** per baby, and a **discharge pack**.
- **Clinical registers**: admissions, delivered patients, births by gender and deliveries by type.

Doctors write everything. Nurses write nursing notes, vitals and the drug chart. Reception can read and print. Every list field picks from a per-clinic master list (`HistoryLookupItem`), and a value the user types is added to that master for next time.

---

## Cross-Repo Impact

| Repo | Impact | Why |
|---|---|---|
| **TenantCore.App** | **All the work** | Clinic data, PDF and print, Blazor UI and API all live here |
| TenantCore.Auth | **None** | `Nurse` is already seeded per clinic (`Auth.Infrastructure/Migrations/20260106080050_SeedApplicationSpecificRoles.cs`). App's User Management dropdown already lists Auth roles, so a clinic admin can already invite a Nurse. The JWT claim shape (`app_roles`) does not change. |
| TenantCore.Admin | **None.** Verification only | New `…Command`s land in the App `ActionLogs` table, which the Log Explorer already reads. No `LogEntry` column is added. Admin's `ClinicReadDbContext` maps no IPD tables. Definition of done: the new action rows appear in `/logs`. |
| Clinic.Notification | None | This feature sends no email |
| TmAmsUI / TmSmSystem | Not applicable | Different platform |

Execution is therefore **App only, in a single repo**, as workspace rule 1 requires.

---

## Spec vs. Codebase: What This Plan Corrects

The spec's §9 assumptions were checked against the code. The table below shows what the plan does about each mismatch. Full reasoning is in DECISIONS.md.

| Spec says / assumes | What the code actually has | Plan |
|---|---|---|
| QuestPDF templates for the card, certificate and pack (§9.4) | Every on-screen print is a Blazor `window.open` page. `PrescriptionPdfGenerator` is email-only, with a hard-coded "Your Clinic" header. The letterhead comes from the Auth Application record and `PrescriptionConfig` (margins, `HideClinicHeader` for pre-printed paper). | **D1**: Blazor print pages. QuestPDF is deferred. |
| `GET /api/ipd-reports/admissions …` (§9.2) | `/api/ipd-reports` is a **billing-gated** prefix in `BillingFeatureGuardMiddleware`. It returns 403 when billing is off. | **D5**: new `api/ipd-clinical-reports` |
| "Confirm whether TenantCore has a nurse role" (§9.5) | Auth has it. App's `AppRoles.Nurse` is in no policy, so a Nurse falls into the reception navigation and gets 403s. | **D4**: `RequireNursing` and `RequireIpdCareTeam`, plus a Nurse navigation block |
| Seed script "skips values that already exist" (§12) | The existing seeds use `InsertData`. `Urine Routine` and `Not Significant` already exist, so a naive seed breaks the unique index. | **D8**: guarded insert-if-missing in the migration |
| Free-text values added to the master | The lookup validator requires at least 3 characters, so `Hb` and `BP` are rejected. Lookup items have no delete or manage UI. | **D8**: minimum length 2, a clinic-owned delete, and a Clinical Lists settings page |
| "Obstetric data for OPD prescriptions" holds LMP and EDD | `PregnancyTenure` already holds LMP, EDD by LMP and EDD by USG, plus Active/Closed and `Outcome`, per patient | **D11**: prefill from the active tenure, and offer to close it on delivery |
| Documents in Blob Storage | `IBlobStorageService.UploadAsync` returns a **10-year SAS URL** and has no read method | **D9**: store only the path and stream through an authenticated endpoint |
| Header: patient number, age, husband or relative | `Patient` has no MR number, no age and no husband or relative field. It has a nullable `DateOfBirth` and an `EmergencyContactName`. | Snapshot `PatientAgeYears`, `RelativeName` and `RelativeRelation` on the clinical record. Patient number is the admission number plus the UHID, derived the same way as `PrescriptionPrint.razor`. |
| Doctors open the IPD Clinical page | The Doctor navigation panel has **no IPD link** (`NavMenu.razor`: "no IPD & beds") | New `/ipd/register` entry page in the Doctor, Nurse and Admin panels |
| Mode of birth includes "Still birth" | — | **D7**: no birth certificate for a still birth. Still births are counted separately in the registers. |

---

## Phasing

The spec's three phases are split into five, so each run of `/execute-feature` is one reviewable, testable unit. **Execute one phase per run.** Each phase ends with a gate.

| Phase | Scope | New entities | Approx. files (new / modified) | Size |
|---|---|---|---|---|
| **1a: Foundation and record** | Nurse policies and navigation. `HistoryItemType` extension, master-list seed and Clinical Lists page. Clinical record with finalize and addenda. IPD Register entry page. IPD Clinical page (Record and Discharge Card tabs). Normal discharge card print. | IpdClinicalRecord, IpdClinicalRecordItem, IpdClinicalRecordAddendum | ~75 / ~16 | L |
| **1b: Core notes** | Progress notes, nursing notes, temperature chart, monitoring chart. Notes tab. The generic entry base and repository. | IpdClinicalNote, IpdClinicalNoteItem, IpdNursingNote, IpdTemperatureEntry, IpdMonitoringEntry | ~95 / ~8 | L |
| **2: Babies and certificate** | Baby records, delivery discharge card, birth certificate with numbering and void, closing the pregnancy tenure. Registers page: delivered patients, births by gender, deliveries by type, all from one fetch. | IpdBabyRecord, ClinicDocumentNumberCounter | ~55 / ~10 | M |
| **3a: Remaining notes** | PV notes, drug chart (medicine master first), lab results (one row per value), procedure records | IpdPvExamination, IpdMedicationChartEntry, IpdLabResult, IpdProcedureRecord, IpdProcedureRecordItem | ~105 / ~6 | L |
| **3b: Documents and pack** | Document upload and download, discharge pack print, per-clinic pack defaults, investigation values on the card | IpdDocument (+ a `ClinicFeatureFlags` column) | ~40 / ~12 | M |

**Totals:** about 370 new files, 16 new DbSets (55 → 71) and 5 EF migrations, one per phase. See the EF Migration section.

---

## Layers Affected

| Layer | Scope of Change |
|---|---|
| Shared | ~45 DTOs under `Dtos/IpdClinical/`. 6 new enums and 1 modified enum (`HistoryItemType`). 2 role groups and 2 policies in `AuthorizationConstants.cs`. |
| Domain | 16 entities, an unmapped `IpdEntryBase`, a generic `IIpdEntryRepository<T>`, 4 specific repository interfaces, and 2 modified interfaces (`IIpdRegistrationRepository`, `IHistoryLookupItemRepository`) |
| Infrastructure | 16 EF configurations, 5 repositories, `ClinicDbContext` (+16 DbSets), DI (including one open-generic registration), `IBlobStorageService.OpenReadAsync` (3b), 4 migrations including the seed |
| Application | New areas `IpdClinicalRecords`, `IpdNotes`, `IpdBabies`, `IpdDocuments`, `IpdClinicalReports`. One shared service, `IIpdClinicalWriteGuard`. One new command in `HistoryLookupItems`. |
| API | 6 new controllers. Policy changes on `ObstetricController`'s history-lookup endpoints. 2 policies registered in `ServiceCollectionExtensions`. A `GetCurrentUserDisplayName()` helper on `ClinicControllerBase`. |
| Web.Client | 3 typed API clients. 5 pages, 4 print pages and ~16 components. NavMenu, `AuthStateService` and `IpdRegistrationList.razor` (a "Clinical" button). |

---

## Shared Conventions

### Every repeatable entry: `IpdEntryBase` (unmapped abstract base, D2)

Every note, chart, lab value, procedure and document inherits these columns. EF maps each concrete type to its own table, with no inheritance mapping.

**Tenant-scoped:** Yes. **Base class:** `AuditableEntity`.

| Property | Type | Constraints |
|---|---|---|
| Id | Guid | PK, generated in the translator |
| ApplicationId | Guid | required; only from `GetApplicationId()` |
| IpdRegistrationId | Guid | required; FK → IpdRegistration, `NoAction` |
| RecordedAt | DateTime (UTC) | required. The clinical date-time the user enters (defaults to now). Not before admission minus 1 day, not after the discharge date (or now) plus a 5-minute skew. |
| RecordedByUserId | Guid | required; from `GetCurrentUserId()`, never from the body |
| RecordedByName | string | required, max 150; snapshot from the JWT name claim |
| IsDeleted | bool | default false (soft delete, D6) |
| DeletedAt | DateTime? | set on soft delete |
| DeletedByUserId | Guid? | set on soft delete |
| CreatedAt / UpdatedAt / RowVersion | — | from `BaseEntity`. `CreatedBy` and `UpdatedBy` are set by the handler with the user id. |

Every concrete table gets the index (`ApplicationId`, `IpdRegistrationId`, `RecordedAt`). Repositories exclude `IsDeleted` rows explicitly, with no global query filter, so the rule stays visible the same way tenant filtering is.

### Write guard: `IIpdClinicalWriteGuard` (Application service, D6)

Every write handler in this feature calls `EnsureWritableAsync(ipdRegistrationId, applicationId, WriteKind)` before doing anything.

| Check | Result |
|---|---|
| The registration is missing or belongs to another clinic | `NotFoundException` (404). Cross-tenant looks like not-found. |
| Registration status is `Cancelled` | `InvalidOperationException` (409) |
| `WriteKind` is Record, Note or Baby, and the clinical record is `Finalized` | 409: "The clinical record is finalized. Add an addendum instead." |
| `WriteKind` is Document | Allowed after finalize. Blocked only when Cancelled. |

The guard returns the registration, which carries `PatientId`, `AdmissionDate`, `DischargeDate` and `Status`, so handlers do not load it again.

---

## Enums (`src/TenantCore.Shared/Enums/`)

| Enum | Values | Phase |
|---|---|---|
| `HistoryItemType` (**modify**, append only and never renumber) | existing 1–9, then PresentingComplaint=10, ObstetricHistory=11, ClinicalExamination=12, Instruction=13, ModeOfDelivery=14, ProcedureDone=15, TreatedWith=16, Complication=17, ConditionAtDischarge=18, AdviceOnDischarge=19, DischargeType=20, BabyDetail=21, Drug=22, Surgeon=23, Assistant=24, Anaesthetist=25, Sister=26 | 1a (all of them, so the seed is done once) |
| `IpdClinicalRecordStatus` | Draft=1, Finalized=2 | 1a |
| `DischargeCardType` | Normal=1, Delivery=2 | 1a |
| `ModeOfBirth` | Normal=1, Vacuum=2, Forceps=3, Lscs=4, LscsWithTubalLigation=5, StillBirth=6 | 2 |
| `ClinicDocumentType` | BirthCertificate=1 | 2 |
| `LabTestCode` | Hb=1, Tlc=2, Platelets=3, BloodGroup=4, Bilirubin=5, Sgot=6, Sgpt=7, Alp=8, TotalProtein=9, Albumin=10, Globulin=11, AgRatio=12, Pt=13, MeanPt=14, Aptt=15, Control=16, Urea=17, Creatinine=18, Bun=19, GlucoseFasting=20, GlucosePostMeal2h=21, GlucoseRandom=22, UrineRoutine=23, Other=99 | 3a |
| `DischargePackSections` (`[Flags]`) | Card=1, ClinicalNotes=2, Investigations=4, Procedures=8, PvNotes=16, NursingNotes=32, TemperatureChart=64, MonitoringChart=128, DrugChart=256 | 3b |

The clinical record accepts these 14 sections, all of them `HistoryItemType` values: PresentingComplaint (printed as "History"), PastMedicalHistory, FamilyHistory, ObstetricHistory, Investigation, ClinicalExamination, Instruction, Diagnosis, ModeOfDelivery, ProcedureDone, TreatedWith, Complication, ConditionAtDischarge, AdviceOnDischarge.

---

## Entity Definitions

### Phase 1a

#### Entity: IpdClinicalRecord *(new; aggregate root, 1:1 with IpdRegistration)*

**Tenant-scoped:** Yes. **Base class:** `AuditableEntity`.

| Property | Type | Constraints |
|---|---|---|
| Id | Guid | PK |
| ApplicationId | Guid | required |
| IpdRegistrationId | Guid | required, **unique**; FK → IpdRegistration, NoAction |
| PatientId | Guid | required; copied from the registration, never from the body |
| DoctorUserId | Guid | required; defaults to the registration's doctor. Used for the card footer. |
| DoctorName | string | required, max 150 |
| PatientAgeYears | int? | 0–120. Prefilled from `Patient.DateOfBirth`. |
| RelativeName | string? | max 150. Prefilled from `Patient.EmergencyContactName`. |
| RelativeRelation | string? | max 50 (Husband, Father, …) |
| Lmp | DateOnly? | prefilled from the active `PregnancyTenure` |
| EddByLmp | DateOnly? | computed as LMP + 280 days when LMP is set and this is blank, using the same rule as the tenure |
| EddByUsg | DateOnly? | prefilled from the active tenure |
| MenstrualHistory | string? | max 256. Suggestions come from the `MenstrualHistory` master. Template default: "3-4 days / 30 days / regular". |
| PostNatalPeriod | string? | max 256 |
| DischargeType | string? | max 256. Value from the `DischargeType` master. |
| PlannedDischargeAt | DateTime? (UTC) | printed in the card header only until the admission is discharged |
| Status | IpdClinicalRecordStatus | Draft by default |
| FinalizedAt / FinalizedByUserId / FinalizedByName | DateTime? / Guid? / string? (150) | set by Finalize |
| RowVersion | byte[] | concurrency token, round-tripped to the client (D10) |

Methods: `Create`, `Update` (throws `DomainValidationException` when finalized), `ReplaceItems`, `Finalize` (requires the registration to be Discharged and at least one Diagnosis item), `AddAddendum` (only when finalized).

#### Entity: IpdClinicalRecordItem *(new)*

**Tenant-scoped:** Yes (D12). `ApplicationId` is copied from the parent record. **Base class:** `BaseEntity`.

| Property | Type | Constraints |
|---|---|---|
| Id | Guid | PK |
| ApplicationId | Guid | required; equals the parent's `ApplicationId` (D12) |
| IpdClinicalRecordId | Guid | FK, cascade delete |
| Section | HistoryItemType | required; one of the 14 record sections |
| Value | string | required, max 256 |
| SortOrder | int | ≥ 0 |

Indexes: (`ApplicationId`, `IpdClinicalRecordId`) and (`IpdClinicalRecordId`, `Section`, `SortOrder`).

#### Entity: IpdClinicalRecordAddendum *(new, append-only)*

**Tenant-scoped:** Yes. **Base class:** `BaseEntity`.

| Property | Type | Constraints |
|---|---|---|
| Id | Guid | PK |
| ApplicationId | Guid | required |
| IpdClinicalRecordId | Guid | FK, cascade |
| Text | string | required, max 2000 |
| AddedAt | DateTime (UTC) | required |
| AddedByUserId | Guid | required |
| AddedByName | string | required, max 150 |

### Phase 1b (all inherit `IpdEntryBase`)

| Entity | Own fields (type, constraint) | Rule |
|---|---|---|
| **IpdClinicalNote** (progress) | SeenByDoctorName (string, required, max 150) · GeneralCondition (string?, 256) · TemperatureF (decimal(4,1)?, 90.0–110.0) · PulsePerMin (int?, 20–250) · BpSystolic (int?, 50–260) · BpDiastolic (int?, 20–160, below systolic) · Spo2Percent (int?, 50–100) · Cvs (string?, 256) · Rs (string?, 256) · Items (IpdClinicalNoteItem) | At least one vital, finding or list item |
| **IpdClinicalNoteItem** (`BaseEntity`, child) | ApplicationId (required; copied from the parent, D12) · IpdClinicalNoteId (FK, cascade) · Section (HistoryItemType: PerAbdomen, PerVaginum, BabyDetail, PresentingComplaint as "complaints", Instruction) · Value (256) · SortOrder | — |
| **IpdNursingNote** | SisterName (string, required, max 150) · Note (string, required, max 2000) | — |
| **IpdTemperatureEntry** | SisterName (string, required, max 150) · TemperatureF (decimal(4,1), required, 90.0–110.0) | — |
| **IpdMonitoringEntry** | SisterName (string, required, max 150) · BpSystolic / BpDiastolic / PulsePerMin / Spo2Percent (int?, same ranges as above) · Bleeding (string?, 100) · UrineOutputMl (int?, 0–5000) · Other (string?, 500) | At least one measurement |

### Phase 2

#### Entity: IpdBabyRecord *(new)*

**Tenant-scoped:** Yes. **Base class:** `AuditableEntity`.

| Property | Type | Constraints |
|---|---|---|
| Id | Guid | PK |
| ApplicationId | Guid | required |
| IpdRegistrationId | Guid | required; FK → IpdRegistration, NoAction. This is the **delivery admission**. |
| MotherPatientId | Guid | required; copied from `registration.PatientId`, never from the body |
| BabyOrder | int | 1–9; assigned by the server as the current maximum plus 1 |
| Sex | Gender | required; **Male or Female only**, as the spec says |
| BirthDateTime | DateTime (UTC) | required; not in the future, not earlier than admission minus 48 hours |
| WeightGrams | int | required, 300–6500 |
| ModeOfBirth | ModeOfBirth | required, `IsInEnum` |
| MctsNumber | string? | max 20, digits only |
| PrintOnCard | bool | default true |
| CertificateNumber | string? | max 30. Unique filtered index on (`ApplicationId`, `CertificateNumber`) WHERE NOT NULL. |
| CertificateIssuedAt / CertificateIssuedByUserId | DateTime? / Guid? | set on issue, cleared on void |
| IsDeleted / DeletedAt / DeletedByUserId | bool / DateTime? / Guid? | soft delete. Blocked (409) while a certificate is issued. |
| RowVersion | byte[] | — |

Indexes: (`ApplicationId`, `IpdRegistrationId`) and (`ApplicationId`, `BirthDateTime`), the second for the deliveries register.

Methods: `Create`, `Update` (sex, birth date-time and weight are locked once a certificate is issued, D7), `SetPrintOnCard`, `IssueCertificate(number, userId)` (throws on still birth), `VoidCertificate()`, `MarkDeleted`.

#### Entity: ClinicDocumentNumberCounter *(new; generic, never decremented)*

**Tenant-scoped:** Yes. **Base class:** `BaseEntity`.

| Property | Type | Constraints |
|---|---|---|
| Id | Guid | PK |
| ApplicationId | Guid | required |
| DocumentType | ClinicDocumentType | required |
| Year | int | required (local year of issue) |
| LastSequence | int | ≥ 0 |
| RowVersion | byte[] | `IsRowVersion()` |

Unique index on (`ApplicationId`, `DocumentType`, `Year`). Method: `Next()`. This mirrors `OpdRegistrationNumberCounter`.

### Phase 3a (all inherit `IpdEntryBase` unless marked)

| Entity | Own fields | Rule |
|---|---|---|
| **IpdPvExamination** | DoneByName (required, 150) · CervicalOs, Effacement, Station, Presentation, Caput, Moulding (string?, 50 each) · Membranes, Pelvis (string?, 100 each) · Others (string?, 1000) | At least one finding |
| **IpdMedicationChartEntry** | MedicineId (Guid?, no FK, because system medicines have a null ApplicationId; checked to exist and to be visible to this clinic) · DrugName (required, 256; snapshot) · Dose (string?, 100) · Route (string?, 50) · SisterName (required, 150) | When `MedicineId` is set, `DrugName` is taken from the medicine |
| **IpdLabResult** (one row per value) | ResultSetId (Guid; groups the values entered together) · TestCode (LabTestCode) · TestName (string?, 100; required when Other) · Value (required, 100) · Unit (string?, 20; from the catalogue) | Index on (`ApplicationId`, `IpdRegistrationId`, `ResultSetId`). Edits and deletes act on a whole set. |
| **IpdProcedureRecord** | Notes (string?, 4000; OT notes) · Items (IpdProcedureRecordItem) | At least one ProcedureDone item |
| **IpdProcedureRecordItem** (`BaseEntity`, child) | ApplicationId (required; copied from the parent, D12) · IpdProcedureRecordId (FK, cascade) · Section (ProcedureDone, Surgeon, Assistant or Anaesthetist) · Value (256) · SortOrder | — |

### Phase 3b

| Entity / change | Fields | Notes |
|---|---|---|
| **IpdDocument** (inherits `IpdEntryBase`) | DisplayName (required, 150) · OriginalFileName (required, 255; **never logged**) · ContentType (required, 100) · SizeBytes (long, at most 10 MB) · BlobPath (required, 500; `ipd/{applicationId}/{ipdRegistrationId}/{documentId}{ext}`) | A soft delete keeps the blob (D9) |
| **ClinicFeatureFlags** (modify) | DischargePackDefaultSections (int, `DischargePackSections` flags). Default: Card, ClinicalNotes, Investigations and Procedures (Q1). | Edited in Settings → Feature Flags |

---

## Authorization Matrix (D4)

| Action | Policy | Roles |
|---|---|---|
| Read the record, notes, babies and documents; get card, pack and register data | `RequireIpdCareTeam` (**new**) | Nurse, Receptionist, Doctor, Clinic Admin, Clinic Manager, System Admin |
| Save or finalize the clinical record; add an addendum | `RequireClinical` | Doctor, Clinic Admin, Clinic Manager, System Admin |
| Progress, PV, lab and procedure notes (create, update, delete) | `RequireClinical` | as above |
| Nursing notes, temperature, monitoring and drug chart (create, update, delete) | `RequireNursing` (**new**) | Nurse, Doctor, Clinic Admin, Clinic Manager, System Admin |
| Baby records (create, update, delete) | `RequireClinical` | — |
| Issue (print) a birth certificate | `RequireClinicStaff` (existing) | Receptionist, Doctor, admins |
| Void a birth certificate | `RequireClinicAdmin` | — |
| Upload a document | `RequireIpdCareTeam` | — |
| Delete a document | `RequireClinical` | — |
| History lookup: GET / POST / DELETE (`api/obstetric/history-lookup`) | `RequireIpdCareTeam` / `RequireNursing` / `RequireClinicAdmin` (GET and POST are **changed** from `RequireClinical`; DELETE is **new**) | — |

Handlers still call `IApplicationAccessValidator.CanAccess` after loading an entity. This is the same defence in depth as `DischargePatientHandler`.

---

## Business Rules

1. **One clinical record per admission.** GET returns the saved record, or a prefilled template with `IsNew = true` when none exists (D11). The first PUT creates the record. No row is created automatically at admission.
2. **Writes follow the edit window** in D6, enforced only by `IIpdClinicalWriteGuard`. Breaking it returns 409.
3. **Finalizing** requires `IpdStatus.Discharged` and at least one Diagnosis item, otherwise 409. There is no un-finalize. Addenda are append-only and print after "Advice on discharge".
4. **Optimistic concurrency** on the record (D10). A stale `RowVersion` returns 409 with "changed by someone else — reload".
5. **Item limits:** at most 30 items per section and 200 per record. Values are trimmed, and duplicates within a section are removed while keeping the first.
6. **Card type:** the default is `Delivery` when the admission has at least one baby that is not deleted, otherwise `Normal`. The print order is spec §4. *Mode of delivery* and *Child details* print on the delivery card only, and *Complications* on the normal card only. Empty sections are left out. Child details lists only babies with `PrintOnCard` set, headed "Baby 1", "Baby 2" when there is more than one.
7. **Card header dates:** the admission date comes from `IpdRegistration.AdmissionDate`. The discharge date is `IpdRegistration.DischargeDate` when discharged, otherwise `PlannedDischargeAt`, otherwise blank. The footer shows the doctor's name with the speciality and registration number from `DoctorProfile`, found by `DoctorUserId`.
8. **Babies** belong to the delivery admission and to the mother. A later admission starts with an empty list, because babies are always queried by `IpdRegistrationId`. `BabyOrder` is assigned by the server.
9. **Closing the pregnancy tenure** (D11): `CreateIpdBabyRecordCommand.ClosePregnancyTenure` is ticked by default in the UI. On the first baby of an admission, if the mother has an Active tenure, it is closed with `Outcome = Delivered` in the same `SaveChanges`.
10. **Certificate** (D7): issued on the first print. Issuing is idempotent. The format is `BC-{yyyy}-{seq:D4}`. It is blocked for a still birth and when the mother's age is unknown. Once issued, sex, birth date-time and weight are locked and the baby cannot be deleted until the certificate is voided by a Clinic Admin with a reason.
11. **Every delete is a soft delete** (D6). Soft-deleted rows are left out of lists, cards, the pack and registers.
12. **Drug chart** picks from the existing `Medicine` master first, using the existing cached search. Only when the clinic has no match does it fall back to the `Drug` lookup.
13. **Registers** accept either a date range (at most 366 days; `fromUtc` and `toUtc` are local-day boundaries converted on the client, the same way as `IpdReports`) or `currentlyAdmitted=true`. They return the complete set, and the client does all slicing (rule 7).
14. **A clinic can delete only the lookup items it owns.** Deleting a global default returns 404 (the handler checks `item.ApplicationId == request.ApplicationId`). Deleting a master value never changes records that already used it, because records store the text.

---

## API Endpoints

The base route `{ipd}` stands for `api/ipd-registrations/{ipdRegistrationId:guid}`. Every controller inherits `ClinicControllerBase` and only calls `sender.Send(...)`.

### Phase 1a

| Method | Route | Request Body | Response | Auth Policy |
|---|---|---|---|---|
| GET | `{ipd}/clinical-record` | — | `IpdClinicalRecordDto` (`IsNew = true` and prefilled when none is saved) | RequireIpdCareTeam |
| PUT | `{ipd}/clinical-record` | `SaveIpdClinicalRecordRequest` (includes `RowVersion`) | `IpdClinicalRecordDto` | RequireClinical |
| POST | `{ipd}/clinical-record/finalize` | `FinalizeIpdClinicalRecordRequest` (`RowVersion`) | `IpdClinicalRecordDto` | RequireClinical |
| POST | `{ipd}/clinical-record/addenda` | `AddIpdClinicalRecordAddendumRequest` | `IpdClinicalRecordAddendumDto` (201) | RequireClinical |
| GET | `{ipd}/discharge-card?type=Normal\|Delivery` | — | `IpdDischargeCardDto` (header, ordered sections, babies, addenda, doctor footer) | RequireIpdCareTeam |
| GET | `api/ipd-clinical-reports/admissions?fromUtc&toUtc&currentlyAdmitted&patientId` | — | `IEnumerable<IpdAdmissionRegisterRowDto>` | RequireIpdCareTeam |
| DELETE | `api/obstetric/history-lookup/{id:guid}` | — | 204 | RequireClinicAdmin |

### Phase 1b

The same four endpoints exist for each `{type}` in `clinical`, `nursing`, `temperature` and `monitoring`. They are split across two controllers: doctor-written types in `IpdDoctorNotesController`, nurse-written types in `IpdNursingNotesController`. Both use the base route `{ipd}/notes`.

| Method | Route | Request Body | Response | Auth Policy |
|---|---|---|---|---|
| GET | `{ipd}/notes/{type}?fromUtc&toUtc` | — | `IEnumerable<{Type}Dto>` ordered by `RecordedAt` | RequireIpdCareTeam |
| POST | `{ipd}/notes/{type}` | `Create{Type}Request` | `{Type}Dto` (201) | `clinical`: RequireClinical; the others: RequireNursing |
| PUT | `{ipd}/notes/{type}/{noteId:guid}` | `Update{Type}Request` | `{Type}Dto` | same as POST |
| DELETE | `{ipd}/notes/{type}/{noteId:guid}` | — | 204 (soft) | same as POST |

### Phase 2

| Method | Route | Request Body | Response | Auth Policy |
|---|---|---|---|---|
| GET | `{ipd}/babies` | — | `IEnumerable<IpdBabyRecordDto>` | RequireIpdCareTeam |
| POST | `{ipd}/babies` | `CreateIpdBabyRecordRequest` (includes `ClosePregnancyTenure`) | `IpdBabyRecordDto` (201) | RequireClinical |
| PUT | `{ipd}/babies/{babyId:guid}` | `UpdateIpdBabyRecordRequest` | `IpdBabyRecordDto` | RequireClinical |
| DELETE | `{ipd}/babies/{babyId:guid}` | — | 204 (soft) | RequireClinical |
| POST | `{ipd}/babies/{babyId:guid}/certificate` | — | `BirthCertificateDto` (issues on the first call; idempotent) | RequireClinicStaff |
| POST | `{ipd}/babies/{babyId:guid}/certificate/void` | `VoidBirthCertificateRequest` (Reason) | 204 | RequireClinicAdmin |
| GET | `api/ipd-clinical-reports/deliveries?fromUtc&toUtc` | — | `IEnumerable<IpdDeliveryRegisterRowDto>` (one row per baby) | RequireIpdCareTeam |

### Phase 3a

The same four endpoints as Phase 1b for `pv` (RequireClinical), `medication` (RequireNursing) and `procedure` (RequireClinical). Lab results work on **sets**:

| Method | Route | Request Body | Response | Auth Policy |
|---|---|---|---|---|
| GET | `{ipd}/notes/lab?fromUtc&toUtc` | — | `IEnumerable<IpdLabResultSetDto>` | RequireIpdCareTeam |
| POST | `{ipd}/notes/lab` | `SaveIpdLabResultSetRequest` (RecordedAt and a list of values) | `IpdLabResultSetDto` (201) | RequireClinical |
| PUT | `{ipd}/notes/lab/{resultSetId:guid}` | `SaveIpdLabResultSetRequest` | `IpdLabResultSetDto` | RequireClinical |
| DELETE | `{ipd}/notes/lab/{resultSetId:guid}` | — | 204 (soft, whole set) | RequireClinical |

### Phase 3b

| Method | Route | Request Body | Response | Auth Policy |
|---|---|---|---|---|
| GET | `{ipd}/documents` | — | `IEnumerable<IpdDocumentDto>` (metadata only) | RequireIpdCareTeam |
| POST | `{ipd}/documents` | multipart: file, DisplayName, RecordedAt. `[RequestSizeLimit]` 10 MB. | `IpdDocumentDto` (201) | RequireIpdCareTeam |
| GET | `{ipd}/documents/{documentId:guid}/content` | — | file stream (`File(stream, contentType, displayName)`) | RequireIpdCareTeam |
| DELETE | `{ipd}/documents/{documentId:guid}` | — | 204 (soft) | RequireClinical |
| GET | `{ipd}/discharge-pack?sections=…&fromUtc&toUtc` | — | `IpdDischargePackDto` (card plus the selected note sets, in one payload) | RequireIpdCareTeam |

---

## Files to Create

Naming follows the repo: commands are `sealed record …Command`, handlers are `sealed class …Handler`, validators are `…CommandValidator`, and translators are `static class …Translator`. Wherever a row says **{Type}**, create one file per type listed for that phase.

### Phase 1a

**Shared (`src/TenantCore.Shared/`)**

| File | Purpose |
|---|---|
| `Enums/IpdClinicalRecordStatus.cs`, `Enums/DischargeCardType.cs` | Enums listed above |
| `Dtos/IpdClinical/IpdClinicalRecordDto.cs` | Full record: scalars, `Items` grouped by section, `Addenda`, `Status`, `RowVersion` (base64), `IsNew` |
| `Dtos/IpdClinical/IpdClinicalRecordItemDto.cs` | Section, Value, SortOrder |
| `Dtos/IpdClinical/SaveIpdClinicalRecordRequest.cs` | Every editable scalar, the item list and `RowVersion` (null on the first save) |
| `Dtos/IpdClinical/FinalizeIpdClinicalRecordRequest.cs` | RowVersion |
| `Dtos/IpdClinical/AddIpdClinicalRecordAddendumRequest.cs`, `IpdClinicalRecordAddendumDto.cs` | Addendum input and output |
| `Dtos/IpdClinical/IpdDischargeCardDto.cs` | Card view model: header, `Sections` (title and values, already in print order), `Babies` (added in Phase 2), `Addenda`, doctor footer, `CardType` |
| `Dtos/IpdClinical/IpdAdmissionRegisterRowDto.cs` | Admission id and number, patient id, name, age and phone, doctor, admission and discharge dates, IPD status, clinical record status (None, Draft or Finalized), baby count |

**Domain (`src/TenantCore.Domain/`)**

| File | Purpose |
|---|---|
| `Entities/IpdClinicalRecord.cs`, `Entities/IpdClinicalRecordItem.cs`, `Entities/IpdClinicalRecordAddendum.cs` | Entities above. Private setters and factory methods, like `IpdRegistration`. |
| `Interfaces/IIpdClinicalRecordRepository.cs` | `GetByRegistrationAsync(ipdRegistrationId, applicationId, tracking)` (includes items and addenda), `GetStatusesForRegistrationsAsync(ids, applicationId)` (for the register) |

**Infrastructure (`src/TenantCore.Infrastructure/`)**

| File | Purpose |
|---|---|
| `Persistence/Configurations/Clinic/IpdClinicalRecordConfiguration.cs`, `…ItemConfiguration.cs`, `…AddendumConfiguration.cs` | Schema `clinic`, constraints, indexes, the unique `IpdRegistrationId`, cascade to children, `IsRowVersion()` |
| `Repositories/IpdClinicalRecordRepository.cs` | Implements the interface above. Tenant-filtered, `AsNoTracking` on reads. |
| Migration `AddIpdClinicalRecord` (generated) | Three tables, plus the **hand-written guarded lookup seed** added to `Up()` (see the EF Migration section) |

**Application (`src/TenantCore.Application/Features/`)**

| File | Purpose |
|---|---|
| `IpdClinicalRecords/Services/IIpdClinicalWriteGuard.cs`, `IpdClinicalWriteGuard.cs` | The edit-window guard (Shared Conventions). Registered in Application DI. |
| `IpdClinicalRecords/Queries/GetIpdClinicalRecordQuery.cs` + handler | Returns the saved record, or the prefilled template from the active tenure, patient date of birth, emergency contact and spec defaults |
| `IpdClinicalRecords/Commands/SaveIpdClinicalRecordCommand.cs` + handler + validator | Upsert. Calls the guard, checks concurrency, replaces items. Implements `IActionLogContext`. |
| `IpdClinicalRecords/Commands/FinalizeIpdClinicalRecordCommand.cs` + handler + validator | Finalize rules (business rule 3) |
| `IpdClinicalRecords/Commands/AddIpdClinicalRecordAddendumCommand.cs` + handler + validator | Append-only addendum |
| `IpdClinicalRecords/Queries/GetIpdDischargeCardQuery.cs` + handler + validator | Puts the card together in print order. Loads `DoctorProfile` by `DoctorUserId`. Phase 2 adds babies and Phase 3b adds investigation values. |
| `IpdClinicalRecords/Translators/IpdClinicalRecordTranslator.cs` | ToEntity, ToDto, ToTemplateDto |
| `IpdClinicalRecords/Translators/IpdDischargeCardTranslator.cs` | Section ordering and card-type filtering in one place |
| `IpdClinicalReports/Queries/GetIpdAdmissionRegisterQuery.cs` + handler + validator | Range or currently-admitted mode, optional `patientId`, at most 366 days |
| `HistoryLookupItems/Commands/DeleteHistoryLookupItemCommand.cs` + handler + validator | Clinic-owned rows only |

**API (`src/TenantCore.Api/Controllers/`)**

| File | Purpose |
|---|---|
| `IpdClinicalRecordController.cs` | Route `api/ipd-registrations/{ipdRegistrationId:guid}`: the clinical-record GET, PUT, finalize and addenda endpoints, plus discharge-card |
| `IpdClinicalReportsController.cs` | Route `api/ipd-clinical-reports`. **Not** under the billing-gated `api/ipd-reports` prefix (D5). |

**Web.Client (`src/TenantCore.Web.Client/`)**

| File | Purpose |
|---|---|
| `Clients/IIpdClinicalApiClient.cs`, `IpdClinicalApiClient.cs` | Record, card and (later) babies, documents and pack calls. Registered with `AddHttpClient` in `Program.cs`. |
| `Clients/IIpdClinicalReportApiClient.cs`, `IpdClinicalReportApiClient.cs` | Register calls |
| `Pages/Ipd/IpdRegister.razor` (`/ipd/register`) | Entry page for doctors, nurses and admins. "Currently admitted" (default) or a date range, plus a patient filter. One fetch per Apply; search and "My patients" are client-side. Each row opens `/ipd/{id}/clinical`. Uses the `opd-*` shell. |
| `Pages/Ipd/IpdClinical.razor` (`/ipd/{Id:guid}/clinical`) | Header strip (patient, admission number, bed, doctor, IPD status, record status badge) and tabs: Record, Notes (1b), Babies (2), Discharge Card, Print. Each tab loads lazily the first time it opens and is then cached. A write updates local state from the response without refetching. |
| `Pages/Ipd/Clinical/ClinicalRecordTab.razor` | Scalars, plus one `HistoryChipField` per section, with Save, Finalize and Add addendum. Read-only for nurses and reception, and once finalized. |
| `Pages/Ipd/Clinical/DischargeCardTab.razor` | Card type toggle, preview through `DischargeCardView`, Print button |
| `Pages/Ipd/Clinical/PrintTab.razor` | Print buttons (the card in 1a, certificates in 2, the pack in 3b) |
| `Components/Ipd/DischargeCardView.razor` | **The single card layout**, used by both the preview and the print page (D1) |
| `Components/Shared/ClinicLetterhead.razor` | Clinic name, address, phone and registration number from the Auth Application. Honours `PrescriptionConfig.HideClinicHeader` and the margins. Modelled on `PrescriptionPrint.razor`'s header, which is **left untouched**. |
| `Components/Shared/DoctorSignatureBlock.razor` | Doctor name, qualification, speciality and registration number |
| `Pages/Ipd/IpdDischargeCardPrint.razor` (`/ipd/discharge-card-print?id&type`) | Print page using `PrintLayout`, `window.open` and a red "✕ Close" button |
| `Pages/Settings/ClinicalListsSettings.razor` (`/settings/clinical-lists`) | Choose a master list type, see global (read-only) and clinic values, add a value, delete one through `ConfirmDialog`. Follows the `VitalsLookup.razor` pattern. |
| `Helpers/HistoryItemTypeLabels.cs` | Display labels for every `HistoryItemType` |

### Phase 1b

**Shared** (`Dtos/IpdClinical/Notes/`):

| File | Purpose |
|---|---|
| `{Type}Dto.cs`, `Create{Type}Request.cs`, `Update{Type}Request.cs`, for each **{Type}** ∈ IpdClinicalNote, IpdNursingNote, IpdTemperatureEntry, IpdMonitoringEntry | 12 DTOs. Each DTO carries the base fields (Id, RecordedAt, RecordedByName). `IpdClinicalNoteDto` also carries `Items`. |

**Domain**

| File | Purpose |
|---|---|
| `Common/IpdEntryBase.cs` | Unmapped abstract base (Shared Conventions), with `MarkDeleted` and `SetRecordedAt` |
| `Entities/IpdClinicalNote.cs`, `IpdClinicalNoteItem.cs`, `IpdNursingNote.cs`, `IpdTemperatureEntry.cs`, `IpdMonitoringEntry.cs` | Entities above |
| `Interfaces/IIpdEntryRepository.cs` | Generic `IIpdEntryRepository<TEntry> : IRepository<TEntry> where TEntry : IpdEntryBase`: `ListForRegistrationAsync(ipdRegistrationId, applicationId, fromUtc?, toUtc?)` (excludes deleted, ordered by RecordedAt, capped at 2000), `GetForRegistrationAsync(id, ipdRegistrationId, applicationId)` (tracked) |

**Infrastructure**

| File | Purpose |
|---|---|
| `Persistence/Configurations/Clinic/{Entity}Configuration.cs` × 5 | One per entity, with the base index on each |
| `Repositories/IpdEntryRepository.cs` | Generic implementation. Uses `Include(items)` for `IpdClinicalNote` through an overridable include hook. |
| Migration `AddIpdCoreNotes` | Five tables |

**Application** (`IpdNotes/`), for each **{Type}** ∈ IpdClinicalNote, IpdNursingNote, IpdTemperatureEntry, IpdMonitoringEntry:

| File | Purpose |
|---|---|
| `Commands/Create{Type}Command.cs`, `Update{Type}Command.cs`, `Delete{Type}Command.cs` | Each carries IpdRegistrationId, the note id where needed, the request, ApplicationId and the user id and name. All implement `IActionLogContext`. |
| `Queries/Get{Type}sQuery.cs` | List for one admission, with an optional range |
| `Handlers/…Handler.cs` × 4 per type | Guard, then translate, then save |
| `Validators/{Type}FieldsValidator.cs` | Shared field rules |
| `Validators/Create{Type}CommandValidator.cs`, `Update{Type}CommandValidator.cs` | `Include()` the fields validator, plus the ids |
| `Translators/{Type}Translator.cs` | ToEntity, ApplyUpdate, ToDto |

**API:** `IpdDoctorNotesController.cs` (clinical) and `IpdNursingNotesController.cs` (nursing, temperature, monitoring). Both use the base route `api/ipd-registrations/{ipdRegistrationId:guid}/notes`.

**Web.Client**

| File | Purpose |
|---|---|
| `Clients/IIpdNotesApiClient.cs`, `IpdNotesApiClient.cs` | All note types |
| `Pages/Ipd/Clinical/NotesTab.razor` | Sub-tab strip (`opd-tab`) |
| `Pages/Ipd/Clinical/Notes/ProgressNotesPanel.razor`, `NursingNotesPanel.razor`, `TemperatureChartPanel.razor`, `MonitoringChartPanel.razor` | Grid with Add, Edit and Delete (through `ConfirmDialog`) and a modal form. The two chart panels also render a trend using the existing `VitalTrendChart.razor`. Sister, doctor and list fields use the lookup or the staff directory (`GET api/Application/{id}/staff-directory?roles=Nurse` / `Doctor`), with free text allowed. |

### Phase 2

| Layer | File | Purpose |
|---|---|---|
| Shared | `Enums/ModeOfBirth.cs`, `Enums/ClinicDocumentType.cs` | Enums |
| Shared | `Dtos/IpdClinical/IpdBabyRecordDto.cs`, `CreateIpdBabyRecordRequest.cs`, `UpdateIpdBabyRecordRequest.cs` | Baby input and output. Create also carries `ClosePregnancyTenure`. |
| Shared | `Dtos/IpdClinical/BirthCertificateDto.cs`, `VoidBirthCertificateRequest.cs` | Certificate data (number, mother name and age, sex, local date and time, weight, MCTS, doctor footer) and the void reason |
| Shared | `Dtos/IpdClinical/IpdDeliveryRegisterRowDto.cs` | One row per baby: admission, mother (name, age, phone, address), baby (order, sex, birth date-time, weight, mode, MCTS, certificate number) |
| Domain | `Entities/IpdBabyRecord.cs`, `Entities/ClinicDocumentNumberCounter.cs` | Entities |
| Domain | `Interfaces/IIpdBabyRecordRepository.cs` | `ListForRegistrationAsync`, `GetForRegistrationAsync`, `GetMaxOrderAsync`, `GetDeliveriesInRangeAsync(fromUtc, toUtc, applicationId)` (with mother and registration) |
| Domain | `Interfaces/IClinicDocumentNumberCounterRepository.cs` | `NextAsync(applicationId, type, year)`: staged, not saved (the OPD counter pattern) |
| Infrastructure | 2 configurations, 2 repositories, migration `AddIpdBabyRecordsAndDocumentCounter` | Includes the unique filtered certificate index |
| Application | `IpdBabies/Commands/CreateIpdBabyRecordCommand`, `UpdateIpdBabyRecordCommand`, `DeleteIpdBabyRecordCommand`, `IssueBirthCertificateCommand`, `VoidBirthCertificateCommand` + handlers + validators | Business rules 8–10. Create closes the tenure through `IPregnancyTenureRepository` in the same save. |
| Application | `IpdBabies/Queries/GetIpdBabyRecordsQuery` + handler; `IpdBabies/Translators/IpdBabyRecordTranslator.cs`, `BirthCertificateTranslator.cs` | — |
| Application | `IpdClinicalReports/Queries/GetIpdDeliveryRegisterQuery` + handler + validator | One fetch for three registers |
| Application (modify) | `GetIpdDischargeCardHandler` / `IpdDischargeCardTranslator` | Add the Delivery card sections and the ticked babies |
| API | `IpdBabiesController.cs` | Route `{ipd}/babies` |
| Web.Client | `Pages/Ipd/Clinical/BabiesTab.razor` | Small table with Add and Edit modal, a print tick, Delete through `ConfirmDialog`, "Print certificate" and, for Clinic Admin only, "Void" |
| Web.Client | `Pages/Ipd/IpdBirthCertificatePrint.razor` (`/ipd/birth-certificate-print?id&babyId=…\|all`) | Calls the issue endpoint for each baby, then renders `ClinicLetterhead`, the three statements, MCTS, the certificate number and `DoctorSignatureBlock`, one page per baby |
| Web.Client | `Pages/Ipd/IpdClinicalRegisters.razor` (`/ipd/registers`) | Tabs: Admissions, Delivered patients, Births by gender, Deliveries by type. A date range and Generate make **one** fetch per dataset. Tabs, grouping, charts and printing (`window.print()` with print CSS) all work in memory (rule 7). |

### Phase 3a

For each **{Type}** ∈ IpdPvExamination, IpdMedicationChartEntry, IpdProcedureRecord, create the same set as Phase 1b: DTOs, entity, configuration, commands, query, handlers, a fields validator plus create and update validators, and a translator. `IpdProcedureRecord` also gets `IpdProcedureRecordItem` with its configuration.

**Lab results are different, because they are saved as sets:**

| Layer | File | Purpose |
|---|---|---|
| Shared | `Enums/LabTestCode.cs`; `Dtos/IpdClinical/Notes/IpdLabResultSetDto.cs`, `IpdLabResultValueDto.cs`, `SaveIpdLabResultSetRequest.cs` | Set-shaped DTOs |
| Shared | `Dtos/IpdClinical/LabTestCatalogue.cs` | Static display name and unit per `LabTestCode`, shared by the server and the client |
| Domain | `Entities/IpdLabResult.cs` | One row per value |
| Application | `IpdNotes/Commands/CreateIpdLabResultSetCommand`, `ReplaceIpdLabResultSetCommand`, `DeleteIpdLabResultSetCommand`, `Queries/GetIpdLabResultSetsQuery` + handlers + validators + `IpdLabResultTranslator` | Replace means soft-deleting the old rows and inserting the new ones, sharing the `ResultSetId` |
| Web.Client | `Pages/Ipd/Clinical/Notes/PvNotesPanel.razor`, `DrugChartPanel.razor` (the medicine search first, then the `Drug` lookup), `LabResultsPanel.razor` (a test-by-date grid), `ProcedurePanel.razor` | Panels |
| Migration | `AddIpdExtendedNotes` | Five tables |

### Phase 3b

| Layer | File | Purpose |
|---|---|---|
| Shared | `Enums/DischargePackSections.cs`; `Dtos/IpdClinical/IpdDocumentDto.cs`, `IpdDischargePackDto.cs` | — |
| Domain | `Entities/IpdDocument.cs` | — |
| Application | `IpdDocuments/Commands/UploadIpdDocumentCommand` (Stream, file name, content type and size, like `UploadPatientPhotoCommand`), `DeleteIpdDocumentCommand`, `Queries/GetIpdDocumentsQuery`, `Queries/GetIpdDocumentContentQuery` + handlers + validators + translator | Signature (magic bytes) check for PDF, JPG and PNG, at most 10 MB |
| Application | `IpdClinicalRecords/Queries/GetIpdDischargePackQuery` + handler + validator | Card plus the selected sections inside the date range, in one payload |
| API | `IpdDocumentsController.cs` | Upload, list, stream, delete |
| Web.Client | `Pages/Ipd/Clinical/Notes/DocumentsPanel.razor`, `Pages/Ipd/IpdDischargePackPrint.razor` (`/ipd/discharge-pack-print?id&sections&from&to`) | The Print tab gains section tick boxes (defaults from the clinic) and a date range |

---

## Files to Modify

| File | Change | Phase |
|---|---|---|
| `src/TenantCore.Shared/Enums/HistoryItemType.cs` | Append values 10–26, with a comment on the dual role (D3) | 1a |
| `src/TenantCore.Shared/Authorization/AuthorizationConstants.cs` | Add `AppRoles.NursingRoles`, `AppRoles.IpdCareTeamRoles`, `AuthPolicies.RequireNursing` and `AuthPolicies.RequireIpdCareTeam`. **Do not** change the existing arrays. | 1a |
| `src/TenantCore.Api/Extensions/ServiceCollectionExtensions.cs` | Register the two new policies with `ClinicRoleRequirement` | 1a |
| `src/TenantCore.Api/Controllers/ClinicControllerBase.cs` | Add `GetCurrentUserDisplayName()` (from the JWT name claim, max 150). `GetApplicationId()` is untouched. | 1a |
| `src/TenantCore.Api/Controllers/ObstetricController.cs` | history-lookup GET moves to `RequireIpdCareTeam` and POST to `RequireNursing`. Add DELETE `history-lookup/{id}`. | 1a |
| `src/TenantCore.Application/Features/HistoryLookupItems/Validators/AddHistoryLookupItemCommandValidator.cs` | Minimum length 3 → 2. Add `HasNoScriptInjection` and `HasNoLinks`. | 1a |
| `src/TenantCore.Domain/Interfaces/IHistoryLookupItemRepository.cs` + implementation | Add `GetClinicOwnedAsync(id, applicationId)` | 1a |
| `src/TenantCore.Domain/Interfaces/IIpdRegistrationRepository.cs` + `IpdRegistrationRepository.cs` | Add `GetRegisterAsync(applicationId, fromUtc?, toUtc?, currentlyAdmitted, patientId?)` (includes Patient, `AsNoTracking`) and `GetForClinicAsync(id, applicationId)` (tenant-filtered, used by the write guard) | 1a |
| `src/TenantCore.Infrastructure/Persistence/ClinicDbContext.cs` | Add DbSets: 3 in 1a, 5 in 1b, 2 in 2, 5 in 3a, 1 in 3b | each |
| `src/TenantCore.Infrastructure/DependencyInjection.cs` | Register the repositories, plus the open-generic `IIpdEntryRepository<>` in 1b | each |
| `src/TenantCore.Application/DependencyInjection.cs` | Register `IIpdClinicalWriteGuard` | 1a |
| `src/TenantCore.Web.Client/Program.cs` | Register the three new typed clients | 1a, 1b |
| `src/TenantCore.Web.Client/Services/AuthStateService.cs` | Add `IsNursing(appId)` and `IsIpdCareTeam(appId)` | 1a |
| `src/TenantCore.Web.Client/Layout/NavMenu.razor` | Doctor panel: add "IPD Patients" (`/ipd/register`) and "IPD Registers" (`/ipd/registers`). Admin panel: add both, plus "Clinical Lists". "Other" panel: new **Nurse block** ("IPD Patients", "My Profile") shown when the user is nursing and not reception. Wrap the existing reception block so every non-nurse sees exactly what they see today. Registers sit **outside** the billing-only block. | 1a (Registers link in 2) |
| `src/TenantCore.Web.Client/Components/HistoryChipField.razor` | The add-new threshold goes from at least 3 to at least 2 characters | 1a |
| `src/TenantCore.Web.Client/Clients/IObstetricApiClient.cs` + implementation | Add `DeleteHistoryLookupItemAsync` | 1a |
| `src/TenantCore.Web.Client/Pages/Ipd/IpdRegistrationList.razor` | Add a "Clinical" button on each row and in the View dialog, navigating to `/ipd/{id}/clinical`. Nothing else in this 2,000-line page changes. | 1a |
| `src/TenantCore.Application/Services/IBlobStorageService.cs` + `AzureBlobStorageService.cs` | Add `OpenReadAsync(blobPath)`, returning the stream and content type | 3b |
| `ClinicFeatureFlags` entity, configuration, DTO, command, handler, validator and translator, plus `FeatureFlagsSettings.razor` | Add `DischargePackDefaultSections` | 3b |

---

## Validation Rules

These are the rules for every string field in this feature, using the `TenantCore.Application.Common` helpers and never an inline regex (ADR-010 §3).

| Field kind | Rule | Why this helper |
|---|---|---|
| Clinical list values (record items, note items, procedure items) and clinical free text (GeneralCondition, Cvs, Rs, PV findings, Note, Other, Notes, addendum Text, MenstrualHistory, PostNatalPeriod, DischargeType) | `NotEmpty` where required, `MaximumLength` (per the entity), `HasNoScriptInjection` and `HasNoLinks` | `SafeText` rejects `&`, `%` and `:`, which existing seeded values contain (for example "Urine Culture & Sensitivity") |
| Staff display names that can carry titles (SisterName, SeenByDoctorName, DoneByName, DoctorName) | `NotEmpty`, `MaximumLength(150)`, `HasNoScriptInjection`, `HasNoLinks` | `NameValidationRules` rejects dots, so "Dr. Rao" and "Sr. Mary" would fail |
| RelativeName | `NameValidationRules.IsValidName`, `MaximumLength(150)` | A plain person name |
| RelativeRelation, Bleeding, Dose, Route, DisplayName (document) | `SafeTextValidationRules.IsSafeText`, `MaximumLength` | Short structured text |
| MctsNumber | `NumericValidationRules.IsDigitsOnly`, `MaximumLength(20)` | — |
| Void reason | `NotEmpty`, `MaximumLength(250)`, `HasNoScriptInjection`, `HasNoLinks` | — |
| Section / Sex / ModeOfBirth / TestCode / CardType | `IsInEnum`. Section must be in the allowed set for that entity. Sex must be Male or Female. | — |
| Vitals and measurements | The ranges in the entity tables. BpDiastolic is below BpSystolic when both are present. | — |
| RecordedAt, BirthDateTime | Inside the window in Shared Conventions / business rule 8, not in the future (`DateValidationRules.IsNotInFuture`) | — |
| Lmp / EddByLmp / EddByUsg | `DateValidationRules.IsValidLmp` for LMP. Each EDD within LMP + 240 to 300 days when both are set. | — |
| Item collections | At most 30 per section and 200 per record | — |
| Register range | `fromUtc <= toUtc`, at most 366 days, unless `currentlyAdmitted` is set | — |
| All ids | `NotEmpty` (not `Guid.Empty`) | — |
| ApplicationId | `NotEmpty`, always required | — |

Validation messages never echo the value entered (no `{PropertyValue}` placeholder), because the values are clinical data.

---

## Multi-Tenancy Checklist

- [ ] `ApplicationId` is on **every** new table, child item rows included (D12), and is the leading column of an index on each table.
- [ ] `ApplicationId` comes only from `GetApplicationId()`. It is never in a request body.
- [ ] `PatientId`, `MotherPatientId`, `RecordedByUserId` and `IpdRegistrationId` are taken from the loaded registration, the JWT or the route, never from the body.
- [ ] Every repository method takes `applicationId` and filters by it. A cross-tenant id returns 404 (the write guard and the repository methods).
- [ ] `GetForRegistrationAsync` filters on **both** `IpdRegistrationId` and `ApplicationId`, so a note id from admission A cannot be edited through admission B's route.
- [ ] `MedicineId` on the drug chart must be a system medicine or one of this clinic's own.
- [ ] The history-lookup delete is limited to the clinic's own rows. Global rows return 404.
- [ ] The document blob path includes `applicationId`, and the download handler checks the document's clinic before opening the stream.
- [ ] The Blazor clients send `X-Application-Id`, which the existing typed-client handler already does.

---

## Logging (ADR-011: mandatory)

Every write is a `…Command`, so it is action-logged automatically. `IActionLogContext` carries **identifiers only**.

| Operation | How it is logged | Searchable context (identifiers only) |
|---|---|---|
| `SaveIpdClinicalRecordCommand` | ActionLogs (automatic) | `ipdRegistrationId=…; clinicalRecordId=…; itemCount=…; created=true\|false` |
| `FinalizeIpdClinicalRecordCommand` | ActionLogs | `ipdRegistrationId=…; clinicalRecordId=…` |
| `AddIpdClinicalRecordAddendumCommand` | ActionLogs | `ipdRegistrationId=…; addendumId=…` |
| `Create/Update/Delete{NoteType}Command` (7 note types) and the three lab-set commands | ActionLogs | `ipdRegistrationId=…; noteType=…; noteId=…` (or `resultSetId=…; valueCount=…`) |
| `Create/Update/DeleteIpdBabyRecordCommand` | ActionLogs | `ipdRegistrationId=…; babyId=…; tenureClosed=true\|false` |
| `IssueBirthCertificateCommand` | ActionLogs | `ipdRegistrationId=…; babyId=…; certificateNumber=…; alreadyIssued=true\|false` |
| `VoidBirthCertificateCommand` | ActionLogs | `babyId=…; voidedCertificateNumber=…`. The reason text is **not** logged. |
| `UploadIpdDocumentCommand` / `DeleteIpdDocumentCommand` | ActionLogs | `ipdRegistrationId=…; documentId=…; sizeBytes=…; contentType=…`. The file name is **not** logged. |
| `DeleteHistoryLookupItemCommand` | ActionLogs | `lookupItemId=…; type=…` |
| Every new GET (record, notes, card, pack, registers, document content) | ApiRequestLogs (automatic when it fails or is slow), plus ApiErrorLogs on exceptions | — |

- [ ] Every failure path is an exception or a status of 400 or above, never an HTTP 200 with an error body.
- [ ] No `ISkipActionLog` anywhere in this feature.
- [ ] **Never logged:** note text, vitals values, diagnosis or other list values, baby sex or weight, **MCTS number** (a personal identifier), patient or mother names, phone or address, file names, addendum text, void reason.
- [ ] Tests assert the `ActionLogContext` string for the clinical-record save, the certificate issue and void, and the document upload (identifiers only).
- [ ] **Definition of done for each phase:** the phase's new action rows are visible in the TenantCore.Admin Log Explorer (`/logs`, "App · Actions").

---

## EF Migration

There is one migration per phase that adds tables. Print each command and **do not run it automatically**.

| Phase | Migration | Contents | Hand-written step |
|---|---|---|---|
| 1a | `AddIpdClinicalRecord` | IpdClinicalRecords, IpdClinicalRecordItems, IpdClinicalRecordAddenda | **Guarded lookup seed** in `Up()` (D8): for every value in the seed table below, insert a global row only when none exists with the same `Type`, a null `ApplicationId` and the same value (compared case-insensitively). Use deterministic GUIDs (new prefixes `e9100000` and up). `Down()` deletes only those GUIDs. |
| 1b | `AddIpdCoreNotes` | 5 tables | — |
| 2 | `AddIpdBabyRecordsAndDocumentCounter` | IpdBabyRecords (with the unique filtered certificate index), ClinicDocumentNumberCounters | — |
| 3a | `AddIpdExtendedNotes` | 5 tables | — |
| 3b | `AddIpdDocumentsAndPackDefaults` | IpdDocuments, and the `ClinicFeatureFlags.DischargePackDefaultSections` column (default 15) | — |

Command (substitute the name):
`dotnet ef migrations add <Name> --project src/TenantCore.Infrastructure --startup-project src/TenantCore.Api --output-dir Persistence/ClinicMigrations`

### Seed mapping (spec §12 to `HistoryItemType`)

| Spec master list | HistoryItemType | Seeded |
|---|---|---|
| Menstrual history | MenstrualHistory (1, existing) | spec values, guarded |
| Past history | PastMedicalHistory (2, existing) | spec values, guarded |
| Family history | FamilyHistory (3, existing) | spec values, guarded ("Not significant" already exists) |
| Per abdomen / Per vaginum (note lists) | PerAbdomen (4) / PerVaginum (5), existing | spec values, guarded |
| Diagnosis | Diagnosis (8, existing) | spec values, guarded |
| Investigation | Investigation (9, existing) | spec values, guarded ("Urine routine" already exists) |
| Presenting history / complaints | PresentingComplaint (10) | spec values |
| Obstetric history | ObstetricHistory (11) | spec values |
| Clinical examination | ClinicalExamination (12) | spec values |
| Instructions (in-stay) | Instruction (13) | spec values |
| Mode of delivery | ModeOfDelivery (14) | spec §12 values |
| Procedure done | ProcedureDone (15) | spec values |
| Treated with | TreatedWith (16) | spec values |
| Complications | Complication (17) | spec values |
| Condition at discharge | ConditionAtDischarge (18) | spec values |
| Advice on discharge | AdviceOnDischarge (19) | spec values |
| Type of discharge | DischargeType (20) | spec values |
| Baby details (note list) | BabyDetail (21) | spec values |
| Drugs (fallback) | Drug (22) | spec values |
| Surgeons / Assistants / Anaesthetists / Sisters | 23 / 24 / 25 / 26 | **None.** These are clinic-specific names. |
| Mode of birth (baby) | — (the `ModeOfBirth` enum, not a lookup) | — |

---

## Implementation Order

Execute **one phase per run** (`/execute-feature ipd-clinical-flow`, naming the phase). Within a phase, follow this order: Shared, Domain, Infrastructure, Application, API, Web.Client, tests, then print the migration. **Gate after each phase:** `dotnet build` is clean, `dotnet test` passes, the migration is printed and applied locally, a manual browser pass works for each role (Doctor, Nurse, Receptionist, Clinic Admin), and the action rows show in the Log Explorer. Then update `current-state.md` and `REGISTRY.md` (that is the execute command's job).

### Phase 1a
1. Shared: the `HistoryItemType` values, the two new enums, the role groups and policies, and the record, card and register DTOs
2. Domain: `IpdClinicalRecord`, `IpdClinicalRecordItem`, `IpdClinicalRecordAddendum`; `IIpdClinicalRecordRepository`; the additions to `IIpdRegistrationRepository` and `IHistoryLookupItemRepository`
3. Infrastructure: 3 configurations, the repository and the repository additions; `ClinicDbContext` (+3); DI
4. Application: `IIpdClinicalWriteGuard` with its DI; the record query, the three commands with their validators, the card query and the translators; the admission register query; the lookup delete command; the lookup validator change
5. API: register the policies; `GetCurrentUserDisplayName()`; `IpdClinicalRecordController`; `IpdClinicalReportsController`; the `ObstetricController` policy changes and delete
6. Web.Client: `AuthStateService`; clients and their registration; `ClinicLetterhead` and `DoctorSignatureBlock`; `DischargeCardView`; `IpdRegister`; `IpdClinical` with the Record, Discharge Card and Print tabs; the card print page; Clinical Lists settings; `HistoryChipField` threshold; NavMenu; the `IpdRegistrationList` button
7. Tests (see below)
8. Generate `AddIpdClinicalRecord`, **then hand-write the guarded seed into `Up()` and `Down()`**, and print the command
9. **GATE**

### Phase 1b
1. Shared: the note DTOs
2. Domain: `IpdEntryBase`, the five entities, `IIpdEntryRepository<T>`
3. Infrastructure: 5 configurations, `IpdEntryRepository<T>`, DbSets (+5), the open-generic DI registration
4. Application: for each of the 4 types, commands, query, handlers, validators and translator
5. API: `IpdDoctorNotesController`, `IpdNursingNotesController`
6. Web.Client: `IIpdNotesApiClient`, `NotesTab` and its four panels
7. Tests, then generate `AddIpdCoreNotes`
8. **GATE**

### Phase 2
1. Shared: enums and DTOs
2. Domain: `IpdBabyRecord`, `ClinicDocumentNumberCounter`, and their interfaces
3. Infrastructure: configurations, repositories, DbSets (+2), DI
4. Application: the baby commands and query, issue and void, the deliveries register, and the delivery card in the card handler and translator
5. API: `IpdBabiesController`, and the deliveries endpoint on `IpdClinicalReportsController`
6. Web.Client: `BabiesTab`, the certificate print page, the Registers page, and the "IPD Registers" navigation link
7. Tests, then generate `AddIpdBabyRecordsAndDocumentCounter`
8. **GATE**

### Phase 3a
1–7 as in Phase 1b, for PV, medication and procedure, plus the lab-set variant. Generate `AddIpdExtendedNotes`. **GATE**

### Phase 3b
1. Shared, Domain, Infrastructure (including `OpenReadAsync` and the `ClinicFeatureFlags` column)
2. Application: documents, the pack query, and the `ClinicFeatureFlags` changes; latest lab values added to the card (spec §4)
3. API: `IpdDocumentsController` and the pack endpoint
4. Web.Client: `DocumentsPanel`, the pack print page, the Print tab's section ticks, and Feature Flags settings
5. Tests, then generate `AddIpdDocumentsAndPackDefaults`
6. **GATE**: full end-to-end pass of spec §1 steps 2–7 for a twin delivery

---

## Test Files to Create

Every file lives under `tests/TenantCore.Application.Tests/Features/{Area}/{Handlers|Validators|Translators}/`, matching the existing IPD test layout, unless it is marked Domain or Api. The ADR-009 coverage for each handler is: the happy path; not found; **cross-tenant returns not found**; the guard's 409 paths. Each validator gets boundary cases, plus the injection inputs (`<script>alert(1)</script>`, `javascript:alert(1)`, `<img src=x onerror=alert(1)>`, a bare `http://` URL) on every field that uses the HTML-sanitization helpers.

| Phase | File(s) | What it covers |
|---|---|---|
| 1a | `IpdClinicalRecords/Handlers/GetIpdClinicalRecordHandlerTests.cs` | Saved record returned. With no record, the template is prefilled from the active tenure, the date of birth and the emergency contact. With no tenure, the dates are blank. Cross-tenant returns 404. |
| 1a | `…/SaveIpdClinicalRecordHandlerTests.cs` | First save creates the record. A later save replaces the items. A stale `RowVersion` returns 409. A finalized record returns 409. A cancelled admission returns 409. Discharged and not finalized succeeds. The log context string is correct. |
| 1a | `…/FinalizeIpdClinicalRecordHandlerTests.cs` | Requires Discharged. Requires a Diagnosis item. Sets the finalized fields. |
| 1a | `…/AddIpdClinicalRecordAddendumHandlerTests.cs` | Only when finalized. Append-only. |
| 1a | `…/GetIpdDischargeCardHandlerTests.cs` | Print order. Empty sections are left out. Complications appear only on the normal card. Discharge date falls back to the planned date. The doctor footer comes from `DoctorProfile`. |
| 1a | `IpdClinicalRecords/Services/IpdClinicalWriteGuardTests.cs` | Every row of the D6 table |
| 1a | `…/Validators/SaveIpdClinicalRecordCommandValidatorTests.cs`, `FinalizeIpdClinicalRecordCommandValidatorTests.cs`, `AddIpdClinicalRecordAddendumCommandValidatorTests.cs` | Allowed sections, 30 and 200 limits, value length 1/256/257, injection cases, age 0/120/121, EDD window |
| 1a | `…/Translators/IpdClinicalRecordTranslatorTests.cs`, `IpdDischargeCardTranslatorTests.cs` | Mapping, template defaults, card section ordering |
| 1a | `IpdClinicalReports/Handlers/GetIpdAdmissionRegisterHandlerTests.cs`, `Validators/GetIpdAdmissionRegisterQueryValidatorTests.cs` | Range and currently-admitted modes, patient filter, 366-day cap |
| 1a | `HistoryLookupItems/Handlers/DeleteHistoryLookupItemHandlerTests.cs`, `Validators/AddHistoryLookupItemCommandValidatorTests.cs` (update) | Clinic-owned delete. A global row returns 404. A 2-character value now passes. Injection cases. |
| 1a | Domain: `tests/TenantCore.Domain.Tests/Entities/IpdClinicalRecordTests.cs` | Update after finalize throws. Finalize preconditions. Addendum before finalize throws. |
| 1a | Api: `tests/TenantCore.Api.Tests/Authorization/IpdClinicalPolicyTests.cs` | `RequireNursing` allows Nurse and Doctor and denies Receptionist. `RequireIpdCareTeam` allows Nurse and Receptionist. `RequireClinicStaff` **still excludes** Nurse (a regression guard). |
| 1b | For each of the 4 types: `IpdNotes/Handlers/Create…`, `Update…`, `Delete…`, `Get…sHandlerTests.cs`; `Validators/Create…`, `Update…CommandValidatorTests.cs`; `Translators/…TranslatorTests.cs` | ADR-009 set, plus: a note id from another admission returns 404; delete sets the soft-delete fields; the list excludes deleted rows; `RecordedAt` window; vitals ranges; "at least one field" rule |
| 2 | `IpdBabies/Handlers/CreateIpdBabyRecordHandlerTests.cs` | Order is max + 1. Mother id comes from the registration. The tenure is closed only on the first baby and only when the flag is set and the tenure is active. |
| 2 | `…/UpdateIpdBabyRecordHandlerTests.cs`, `DeleteIpdBabyRecordHandlerTests.cs` | Locked fields after a certificate is issued. Delete is blocked while a certificate is issued. |
| 2 | `…/IssueBirthCertificateHandlerTests.cs`, `VoidBirthCertificateHandlerTests.cs` | First issue sets the number and format. A second issue returns the same number and does not advance the counter. Still birth returns 409. Unknown mother age returns 409. Void clears the fields, and the next issue gets a new number. |
| 2 | `IpdClinicalReports/Handlers/GetIpdDeliveryRegisterHandlerTests.cs` | One row per baby. Deleted babies are excluded. Range filter. |
| 2 | Validators and translators for each command above | Sex Male or Female only, weight 299/300/6500/6501, MCTS digits only, birth date-time window |
| 2 | Domain: `IpdBabyRecordTests.cs`, `ClinicDocumentNumberCounterTests.cs` | Certificate locks. `Next()` is monotonic and never reused. |
| 3a | The 1b set for PV, medication and procedure; lab-set handler, validator and translator tests | Medicine visibility check, lab-set replace semantics, `TestName` required for Other |
| 3b | `IpdDocuments/Handlers/Upload…`, `Delete…`, `GetIpdDocumentContentHandlerTests.cs`; validator tests | Bad signature, oversized file and disallowed type are rejected. Blob path contains the clinic id. Cross-tenant download returns 404. Log context has no file name. |
| 3b | `IpdClinicalRecords/Handlers/GetIpdDischargePackHandlerTests.cs` | Only the selected sections, inside the date range, deleted rows excluded |

---

## Open Questions / Risks

| # | Item | Impact | Mitigation / default |
|---|---|---|---|
| R1 | **Sign-off on D1** (print pages instead of QuestPDF). This is the largest departure from the spec. | Changes about 15 files in every phase | Build D1. The card data is already assembled into a DTO on the server, so a QuestPDF renderer can be added later without rework. |
| R2 | Q1–Q6 in DECISIONS.md are still product decisions | Small. Each default is cheap to change. | The plan builds the stated defaults |
| R3 | **Size.** About 370 new files across five phases | Review fatigue; QA cycles (the previous IPD plan needed 9 follow-up phases) | One phase per run, a gate after each, and a browser pass per role before moving on |
| R4 | The Phase 1a migration has a hand-written seed | A typo could fail the migration in production | Guarded inserts are idempotent. Test the migration on a copy of a production database before deploying. |
| R5 | `HistoryItemType` now does two jobs (D3) | Someone might renumber it later | Add a comment on the enum, and note that `BillingItem` already uses the same "never renumber" convention |
| R6 | Server local time sets the certificate year (D7) and the register's local-day boundaries | A certificate issued just after midnight UTC on 1 January could get the previous year | Use the same convention as the IPD admission number (OBS-1). Confirm the App Service time-zone setting at deploy. |
| R7 | Nurse navigation in the "Other" panel | Could hide reception items from users who are both reception and nurse | Show the reception block when `IsReception`, and the Nurse block only when nursing and **not** reception. Covered in the per-role browser pass. |
| R8 | Global gynae seeds are visible to non-gynae clinics (Q6) | Some clutter in their autocomplete | Accept for now. Per-speciality seeding is future work. |
| R9 | `PrescriptionPrint.razor` keeps its own letterhead markup while the new `ClinicLetterhead` copies it | Two copies of the letterhead layout | Out of scope here, following the safe-fix rule "do not refactor surrounding code". Log it as a follow-up. |

---

## Execution Record (2026-11-21)

**Status:** Phases 1a, 1b, 2, 3a and 3b are all executed on branch `feature/ipd-clinical-flow`. Nothing is committed; the user commits.

| Gate | Result |
|---|---|
| Build | Clean, with no new warnings |
| Tests | 2193 pass, 0 fail (baseline 1874, so 319 new) |
| Migrations | 5 generated, **not applied**: `20261121072258_AddIpdClinicalRecord` (with the guarded seed in `.Seed.cs`), `20261121074834_AddIpdCoreNotes`, `20261121080345_AddIpdBabyRecordsAndDocumentCounter`, `20261121081519_AddIpdExtendedNotes`, `20261121082817_AddIpdDocumentsAndPackDefaults` (hand-edited: the `defaultValue` for existing clinics is 15) |
| D12 | Every new table has a non-null `ApplicationId` that leads an index. Checked in every generated migration. |
| Browser pass per role, Log Explorer check | **Not done.** They need a database and a deployed environment; see `.10x/reviews/`. |

### Where the build differs from this plan

| Planned | Built | Why |
|---|---|---|
| One DTO per file | DTOs grouped per area (`Dtos/IpdClinical/*Dtos.cs`) | Repo convention: `IpdDepositDto.cs` already holds 11 records |
| Separate Create/Update request DTOs | One `Save…Request` per note type | Create and update take identical fields |
| One file per command, query, handler and validator for each note type | Grouped per note type, with shared `IpdEntryListHandlerBase` / `IpdEntryDeleteHandlerBase` and validator bases | About 370 near-identical files became 177 |
| Author name from a JWT name claim (`GetCurrentUserDisplayName()`) | `IClinicStaffNameResolver` reading the Auth staff directory (D13) | The access token has no name claim |
| The treating doctor sent in the request | Copied from the admission on every save | Keeps the card footer from naming an arbitrary user |
| A Print tab in Phase 1a | The card print button sits on the Discharge Card tab; the Print tab arrived with the pack in 3b | Nothing else to put in it before 3b |
| Pack defaults edited in `FeatureFlagsSettings.razor` | A "Save ticks as clinic default" button on the Print tab (Clinic Admin), with its own command and endpoints | Leaves the shared feature-flags update untouched |
| `GET …/discharge-pack` returning the pack | Built as planned; the server composes it from the existing list queries | Every section obeys the same rules as its own tab |
| A baby count on the admission register | Not built | Not needed for the Registers page |
| — | Added a `BirthBeforeAdmissionAllowance` of 48 hours | A baby may be born before the admission is keyed in |
| — | Baby rows store the last void (number, reason, time, user) | Traceability on the row, beyond the action log |
| — | The Dashboard sends a nurse-only user to `/ipd/register` | Their reception dashboard would only show 403s |

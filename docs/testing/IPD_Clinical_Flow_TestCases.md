# IPD Clinical Flow — Clinical Record, Notes & Charts, Babies, Discharge Card, Registers — QA Test Cases

> **STATUS: ✅ CLOSED (QA run 6, 16-Dec-2026, Chrome, UI).** All 10 defects (DEF-IPDC-01 to -10) and all observations are closed. DEV-1 is by design, DEV-2 is verified fixed. Not run and skipped (no defect, nothing blocking): the QA run 1 cases listed under *Not run* (S01, S02, F07, K18, K27, L07, M01–M03, N02), the 429 `Retry-After` header on the login response, the discharge pack print (E08), and a real two-machine rate-limit check (dev's one-machine run on the IIS Auth is accepted). See [QA run 6](#qa-run-6-results-16-dec-2026).
>
> *QA run 5 (16-Dec-2026), kept for history:* **QA RUN 5 DONE (16-Dec-2026, Chrome, UI).** Testing is closed on the QA side. All 10 defects and 9 observations are closed except two items that need a developer answer: (1) DEF-IPDC-10, single-machine two-client check, could not be run from QA's shell (see QA run 4); (2) FND-SEC-01, non-owner sole admin: the deactivation was **not refused**. The clinic still has an active owner, so this may be by design; dev to confirm (DEV-1 below). One low item for dev: DEV-2. Earlier history below.
>
> *QA run 3 (04-Dec-2026), kept for history:* **QA RUN 3 DONE (04-Dec-2026, Chrome, UI + API).** Closed: OBS-IPDC-09 (friendly 429 message) and OBS-IPDC-02 (lab unit). DEF-IPDC-10 is the only item left open: it needs one check on two real machines (machine 2 signs in while machine 1 is locked out). Not run: FND-SEC-01 non-owner sole admin, and the QA run 1 cases listed under *Not run*. Earlier history below.
>
> *QA run 2 (04-Dec-2026), kept for history:* **QA RUN 2 DONE (04-Dec-2026, Chrome, UI + API).** Closed: DEF-IPDC-01 to -09 and FND-SEC-01, -02, -04, -05. DEF-IPDC-10 is verified for a single client (5 wrong logins then 429); the two-machine isolation case was not run, so it stays open for that one check. Still open for QA: OBS-IPDC-02 (lab unit) was not retested. New observation OBS-IPDC-09 is for dev. See [QA run 2 results](#qa-run-2-results-04-dec-2026).
>
> *Fix round 1 (28-Nov-2026), kept for history:* 9 of 10 defects fixed; DEF-IPDC-10 deferred (TenantCore.Auth repo). 5 of the 8 observations fixed.
>
> *QA run 1 (28-Nov-2026), kept for history:* ❌ tested, defects open. 171 cases: 135 pass, 10 fail, 18 partial, 2 blocked, 6 not run. 10 defects logged (1 outside this feature).

| Item | Detail |
|---|---|
| Repo | TenantCore.App |
| Branch | `feature/ipd-clinical-flow` (from `main` at `5cd98d6`). Nothing is committed yet. |
| Related docs | [`plan/ipd-clinical-flow/PLAN.md`](../../plan/ipd-clinical-flow/PLAN.md) · [`DECISIONS.md`](../../plan/ipd-clinical-flow/DECISIONS.md) (D1–D13) · [`.10x/reviews/2026-11-21-qa-report.md`](../../.10x/reviews/2026-11-21-qa-report.md) · [`.10x/reviews/2026-11-21-security-review.md`](../../.10x/reviews/2026-11-21-security-review.md) |
| Build/unit-test status at hand-off | `TenantCore.slnx` builds with 0 errors in both Visual Studio 2022 MSBuild and the `dotnet` CLI. Full suite re-run on 28-Nov-2026: **2,193 tests passing, 0 failed** (Domain 177, Application 1,468, Api 386, Infrastructure 141, Web.Client 21). |
| Build/unit-test status after fix round 1 | 0 errors in Visual Studio 2022 MSBuild (web client rebuilt from scratch) and the `dotnet` CLI. **2,248 tests passing, 0 failed** (Domain 177, Application 1,487, Api 404, Infrastructure 147, Web.Client 33): 55 new tests. No new migration and no database change. Nothing is committed. |
| Tested by | Claude (AI assistant), at the repo owner's request |
| Tested on | 28-Nov-2026, machine time zone IST (UTC+05:30) |
| Environment | Local — `https://localhost:7246` (Auth on local IIS). Main clinic: Clinic One Care (`CLINIC1`). Second clinic for isolation cases: Clinic 4 (`CLC4`). Use the same accounts as [`IPD_Admin_Ward_Bed_Admission_E2E_TestReport.md`](IPD_Admin_Ward_Bed_Admission_E2E_TestReport.md), plus the new Nurse account below. |

**Result legend:** ✅ Pass · ❌ Fail · ⛔ Blocked · 🟣 By design · ⚪ Not run · 🔶 Partial (checked part passed, rest not run)

---

## What this feature adds (context for QA)

1. **Clinical Record** per admission: history, examination, diagnosis, treatment, discharge advice and LMP/EDD.
   - Doctors write it; the whole care team can read it.
   - It can be **finalized only after discharge**. After that it is locked, and corrections go in as **addenda**.
2. **Notes & Charts**, in 9 sub-tabs:
   - Doctors write progress notes, PV notes, investigations and procedures.
   - Nurses (and doctors) write nurse notes, the temperature chart, the monitoring chart and the drug chart.
   - Anyone in the care team can upload documents.
3. **Babies and birth certificates:**
   - Certificates are numbered `BC-{year}-{0001}`, per clinic and per year.
   - A still birth gets no certificate.
   - Once a certificate is issued, the baby's key facts are locked. Only a Clinic Admin can void a certificate, and a voided number is never reused.
4. **Discharge Card** (Normal or Delivery), a **Discharge Pack** where you pick the sections, and print pages.
5. **IPD Registers:** Admissions, Delivered patients, Births by gender and Deliveries by type. They are **not** behind the billing gate.
6. **Clinical Lists** settings: the master lists behind the chip fields. The minimum value length is now 2, so "Hb" is allowed.
7. A new **Nurse** menu.
   - Nurse is a new role group used only by these IPD clinical screens.
   - Nurses are still **not** in the reception or clinical groups, so they cannot discharge, register patients or use OPD.
8. **Clinic isolation:** every new table stores the clinic (`ApplicationId`), child rows included. Nothing can be read or written across clinics.
9. **Author names:** the "recorded by" name on every entry comes from the server, as the signed-in user's name in the clinic staff list. It cannot be typed or forged.

## Who can do what

This is the permission matrix the **API** enforces. The UI hides the buttons a role can't use. Clinic Manager behaves like Doctor except in the three "Clinic Admin only" rows.

| Action | Nurse | Receptionist | Doctor | Clinic Admin | Clinic Manager |
|---|---|---|---|---|---|
| View clinical record, notes, babies, documents, card, pack, registers, master lists | ✅ | ✅ | ✅ | ✅ | ✅ |
| Edit / finalize clinical record, add addendum | ❌ | ❌ | ✅ | ✅ | ✅ |
| Progress notes, PV notes, Investigations, Procedures (add / edit / delete) | ❌ | ❌ | ✅ | ✅ | ✅ |
| Nurse notes, Temperature, Monitoring, Drug chart (add / edit / delete) | ✅ | ❌ | ✅ | ✅ | ✅ |
| Add / edit / delete baby | ❌ | ❌ | ✅ | ✅ | ✅ |
| Issue / print birth certificate | ❌ | ✅ | ✅ | ✅ | ✅ |
| **Void** birth certificate | ❌ | ❌ | ❌ | ✅ | ❌ |
| Upload / download document | ✅ | ✅ | ✅ | ✅ | ✅ |
| Delete document | ❌ | ❌ | ✅ | ✅ | ✅ |
| Add a master-list value (from any chip field) | ✅ | ❌ | ✅ | ✅ | ✅ |
| **Delete** own master-list value | ❌ | ❌ | ❌ | ✅ | ❌ |
| **Save** discharge-pack default ticks | ❌ | ❌ | ❌ | ✅ | ❌ |

What happens to writes as the admission moves through its states:

| Admission state | Clinical record | Notes & babies | Addenda | Documents |
|---|---|---|---|---|
| Admitted | Writable | Writable | — | Writable |
| Discharged, record not finalized | Writable (late charting is normal) | Writable | — | Writable |
| Record finalized | **Locked (409)** | **Locked (409)** | Doctors can add | Writable (outside reports arrive late) |
| Cancelled | Read-only (409) | Read-only (409) | — | Read-only (409) |

## Required test data / accounts

| Account (Clinic One Care) | Purpose |
|---|---|
| **Nurse** with the Nurse role **only**. This is new: earlier reports found no Nurse account, so create one with Clinic Admin → Staff → Invite. | Every nurse case |
| Receptionist (Recep One) | Reception cases, certificates, discharge and cancel |
| Doctor A (Doctor One) and **Doctor B** (Doctor Two) | Doctor cases, author names, concurrent edits (B10) |
| Clinic Admin. The existing admin is also a Doctor, so enter via **"Clinic Admin"** for admin cases. | Void, Clinical Lists, pack defaults |
| Clinic Manager (optional) | I10 |
| A user who belongs to **both** Clinic One Care and Clinic 4, plus one who belongs to Clinic One Care only | Isolation cases (section L) |
| A clinic with **billing turned off** | F07 |

| Test data (create in Clinic One Care) | Used by |
|---|---|
| **P1 "IPDC Twin"**: female, active pregnancy with LMP about 39 weeks ago, admitted to a bed | Clinical record, notes, twins, certificates, delivery card, registers |
| **P2 "IPDC Normal"**: admitted, no babies | Normal card, discharge, then finalize |
| **P3 "IPDC Cancel"**: admitted, then cancelled within the cancel window | Read-only checks |
| **P4 "IPDC Still"**: admitted, one still-birth baby | Still-birth rules, registers |
| At least one medicine in the **Medicines** master | Drug chart (C11) |
| Files: a small real `.pdf`, a `.jpg`, a `.png`, a `fake.pdf` (a renamed `.exe` or `.txt`), a `.docx`, and a PDF **over 10 MB** | Documents (section H, J18) |

## Before testing

1. Back up the local database, then apply the **5 new migrations**:
   ```
   dotnet ef database update --project src/TenantCore.Infrastructure --startup-project src/TenantCore.Api
   ```
   The migrations are `20261121072258_AddIpdClinicalRecord` (with seed data), `20261121074834_AddIpdCoreNotes`, `20261121080345_AddIpdBabyRecordsAndDocumentCounter`, `20261121081519_AddIpdExtendedNotes` and `20261121082817_AddIpdDocumentsAndPackDefaults`. Without them every new screen fails at runtime.
2. Set **blob storage** in the API's local config: `BlobStorage:ConnectionString` / `ContainerName` (Azurite or a dev storage account). Without it, document uploads fail.
3. Press **Ctrl+F5** after the deploy so the new web client loads. An earlier round lost time to a cached old client.
4. Keep **DevTools → Network** open. Several cases check that clicking around sends *no* extra API call (workspace rule 7).
5. The certificate year and the register day boundaries use the **server's local time**. Note the machine's time zone in the header.

## How to run the API cases

- **Base URL:** `https://localhost:7246`. Every path below starts with `/api`.
- **Headers:**
  - `Authorization: Bearer <token>`
  - `X-Application-Id: <clinic id>`
  - `Content-Type: application/json`
  - Copy the token and clinic id from any `/api` request in DevTools → Network after logging in as that role.
- **Placeholders:**
  - `{reg}` = the admission id (from the page URL `/ipd/{reg}/clinical`).
  - `{noteId}`, `{babyId}`, `{documentId}`, `{resultSetId}` come from the list GET responses.
- **Enums are numbers** (Appendix A). **Times** are ISO UTC, e.g. `2026-11-28T09:30:00Z`; use `Z`, because an unencoded `+05:30` in a query string becomes a space. **Dates** (LMP/EDD) are `yyyy-MM-dd`.
- **Request bodies** are in Appendix B.
- **Status codes:**

  | Code | Meaning |
  |---|---|
  | **200 / 201 / 204** | OK / created / deleted |
  | **400** | Validation; the message is in `detail` |
  | **401** | No or invalid token |
  | **403** | Role not allowed, or not a member of that clinic |
  | **404** | Not found, deleted, or belongs to another admission or clinic |
  | **409** | Business rule refused (locked, finalized, conflict); the message is in `detail` |

**Endpoints under test:**

| Area | Method and path |
|---|---|
| Clinical record | `GET`/`PUT /ipd-registrations/{reg}/clinical-record` · `POST …/clinical-record/finalize` · `POST …/clinical-record/addenda` |
| Card and pack | `GET /ipd-registrations/{reg}/discharge-card?type=1\|2` · `GET …/discharge-pack?sections=&fromUtc=&toUtc=` |
| Doctor notes | `GET`/`POST /ipd-registrations/{reg}/notes/{clinical\|pv\|procedure}` · `PUT`/`DELETE …/{noteId}` · lab: `…/notes/lab` and `…/notes/lab/{resultSetId}` |
| Nursing notes | `GET`/`POST /ipd-registrations/{reg}/notes/{nursing\|temperature\|monitoring\|medication}` · `PUT`/`DELETE …/{noteId}` |
| Babies | `GET`/`POST /ipd-registrations/{reg}/babies` · `PUT`/`DELETE …/babies/{babyId}` · `POST …/babies/{babyId}/certificate` · `POST …/babies/{babyId}/certificate/void` |
| Documents | `GET`/`POST /ipd-registrations/{reg}/documents` (POST is multipart) · `GET …/documents/{documentId}/content` · `DELETE …/documents/{documentId}` |
| Registers | `GET /ipd-clinical-reports/admissions?currentlyAdmitted=true` or `?fromUtc=&toUtc=` · `GET /ipd-clinical-reports/deliveries?fromUtc=&toUtc=` |
| Master lists | `GET`/`POST /obstetric/history-lookup` · `DELETE /obstetric/history-lookup/{id}` |
| Pack defaults | `GET`/`PUT /clinic-settings/discharge-pack-defaults` |

## Suggested run order

Run **S** first, then **A**. Then do **B** up to B11 and **C**, **D** and **H** on P1, which is still admitted. Next do **E** and **F**, then discharge P2 and run B12–B18. **G** is next, then the API sections **I**, **J**, **K** and **L**, and finally **M** and **N**.

## Out of scope

- Load and performance.
- Two certificate issues in the same millisecond. A unique index and unit tests cover this.
- Billing, deposits and payment gateways (see the IPD E2E report).
- The Log Explorer itself. Only check that this feature's rows appear (section M).
- A production Azure Blob container. Local blob storage is enough.

---

## Test run summary — QA run 1 (28-Nov-2026)

| Section | ✅ Pass | ❌ Fail | 🔶 Partial | ⛔ Blocked | ⚪ Not run | Total |
|---|---|---|---|---|---|---|
| S | 1 | 0 | 1 | 1 | 0 | 3 |
| A | 9 | 2 | 0 | 0 | 0 | 11 |
| B | 16 | 0 | 1 | 0 | 0 | 17 |
| C | 11 | 1 | 6 | 0 | 0 | 18 |
| D | 12 | 1 | 3 | 0 | 0 | 16 |
| E | 6 | 1 | 4 | 0 | 0 | 11 |
| F | 8 | 0 | 0 | 1 | 0 | 9 |
| G | 5 | 0 | 0 | 0 | 0 | 5 |
| H | 6 | 0 | 1 | 0 | 0 | 7 |
| I | 12 | 0 | 0 | 0 | 0 | 12 |
| J | 18 | 2 | 0 | 0 | 0 | 20 |
| K | 24 | 1 | 1 | 0 | 1 | 27 |
| L | 5 | 1 | 0 | 0 | 1 | 7 |
| M | 0 | 0 | 0 | 0 | 3 | 3 |
| N | 2 | 1 | 1 | 0 | 1 | 5 |
| **All** | 135 | 10 | 18 | 2 | 6 | 171 |

**How it was tested**

- UI cases: Chrome against `https://localhost:7246`, driven and read through page scripting. Screenshots were unavailable, so **layout, styling and print margins were not checked visually**.
- API cases: calls from the browser session with each role's token. Where a row says (API) in a UI section, the rule was checked through the API and the UI message or control was not exercised.
- 🔶 Partial = what was checked passed; the Actual Result says what was not run. Do not count these as passed.
- Machine time zone: IST (UTC+05:30). The build tested is the app already running locally from the feature branch (uncommitted work).

**Accounts** (agreed local test password; all `@gmail.com`)

| Account | Role |
|---|---|
| `awez1411+clinic1admin` | Clinic One: Doctor + Clinic Admin |
| `awez1411+clinic1admin2` | Clinic One: Clinic Admin |
| `awez1411+clinic1_recep1` | Clinic One: Receptionist |
| `awez1411+clinic1_doctor1`, `awez1411+clinic1_doctor2` | Clinic One: Doctor |
| `awez1411+clinic1_nurse1` (created in this run) | Clinic One: Nurse only |
| `awez1411+clinic1_manager1` (created in this run) | Clinic One: Clinic Manager |
| `awez1411+clinic2admin` | Clinic 2 admin/doctor and Clinic One receptionist (two-clinic user) |
| `awez1411+cl4`, `awez.vtt+cl4` | Clinic 4: admin/doctor, receptionist |

**Test data left in the local database**

- Admissions `IPD-20261128-0001` to `-0007`: IPDC Twin (P1), Normal (P2, finalized, 2 addenda), Cancel (P3), Still (P4), Extra (P5, stuck at the baby limit, see DEF-IPDC-02), Draft (P6), Pregopen (P7).
- P1: Baby 1 certificate was voided; Baby 2 holds `BC-2026-0002`.
- Clinic 4: patient IPDC ClinicFour (not admitted) and medicine IPDC QA CL4 Only Med.
- Clinic One list values: Sister Test, and diagnosis Hb.

---

## Test cases

### S. Setup

| TC ID | Area | Scenario | Steps | Expected Result | Actual Result | Result | Defect |
|---|---|---|---|---|---|---|---|
| TC-IPDC-S01 | Setup | Migrations applied | Apply the migrations (see *Before testing*) → check the EF migrations history table in SSMS | All 5 migration ids are present. The `clinic` schema has the 16 new tables listed in Appendix C. | SSMS not available to the tester. Not verified directly; the new endpoints work, so the tables appear to be there (inference). | ⛔ |  |
| TC-IPDC-S02 | Setup | Default list values are seeded once | Clinic Admin → Settings → Clinical Lists → pick "Investigation" → run `dotnet ef database update` again → reopen the list | Defaults are present (e.g. Hb, Blood group and Rh, Urine routine, HIV, USG obstetric) with **no Delete** button, because they are system values. The second update changes nothing and adds no duplicates. | System defaults (Hb, Blood group and Rh, Urine Routine, HIV, USG obstetric) shown with no Delete. The second `database update` was not run. | 🔶 |  |
| TC-IPDC-S03 | Setup | New web client is loaded | Ctrl+F5 as each role | The menus in A01–A04 appear. If they don't, the browser is still serving the old client. | As expected. | ✅ |  |

### A. Access and navigation (UI)

| TC ID | Area | Scenario | Steps | Expected Result | Actual Result | Result | Defect |
|---|---|---|---|---|---|---|---|
| TC-IPDC-A01 | Menu | Nurse-only menu | Log in as Nurse → enter Clinic One Care | The menu shows **only** IPD Patients and IPD Registers: no OPD, Patients, IPD & Beds, Reports or Settings. Opening the Dashboard redirects to `/ipd/register`. | As expected. | ✅ |  |
| TC-IPDC-A02 | Menu | Doctor menu | Log in as Doctor | The existing doctor items plus **IPD Patients** and **IPD Registers**. No IPD & Beds. | Doctor-only user (Doctor One) gets the reception menu (Patient Reg., OPD Queue, IPD & Beds, Counter, Expenses, Handovers, IPD Reports …). A dual-role user entering by Doctor Panel gets the correct doctor menu. | ❌ | DEF-IPDC-03 |
| TC-IPDC-A03 | Menu | Receptionist menu | Log in as Receptionist | IPD & Beds, **IPD Patients** and **IPD Registers** are present. | As expected. | ✅ |  |
| TC-IPDC-A04 | Menu | Clinic Admin menu | Enter via "Clinic Admin" | IPD & Beds, IPD Patients, IPD Registers and **Settings → Clinical Lists** are present. | As expected. | ✅ |  |
| TC-IPDC-A05 | IPD Patients | Currently admitted | Open IPD Patients | The default "Currently admitted" view lists every admitted patient with columns Admission, Patient, Doctor, Admitted, Discharged, Bed, Status and Clinical record (badge "Not started", "Draft" or "Finalized"), plus an **Open** button. | As expected. | ✅ |  |
| TC-IPDC-A06 | IPD Patients | Admitted between | Click "Admitted between" → choose dates → Apply | Admissions in the range are listed, including discharged and cancelled ones, with correct status badges. | Cancelled admissions are missing: P3 is not listed (0 cancelled among 26 rows). | ❌ | DEF-IPDC-05 |
| TC-IPDC-A07 | IPD Patients | Search is client-side | With Network open, type part of a patient name, then an admission no., a phone number and a doctor name | The list filters as you type. **No** `/api` request is sent while typing; only Apply loads data. | As expected; no API calls while typing. | ✅ |  |
| TC-IPDC-A08 | Clinical page | Open an admission | Click Open on P1 | URL is `/ipd/{id}/clinical`. The header shows the patient name, admission no., admission date-time, ward/room/bed, "Dr. *name*", and the status and record badges. Tabs: Clinical Record, Notes & Charts, Babies, Discharge Card, Print. "← IPD Patients" goes back. | As expected. | ✅ |  |
| TC-IPDC-A09 | Clinical page | Entry from the admissions list | Receptionist → IPD & Beds → admissions list → **Clinical** on P1 | Opens the same clinical page. | As expected (path: IPD & Beds → ≡ List → Clinical). | ✅ |  |
| TC-IPDC-A10 | Clinical page | Visited tabs reuse their data | On P1, open each tab once, then click back through them with Network open | Returning to a visited tab sends **no** new `/api` request. | As expected. | ✅ |  |
| TC-IPDC-A11 | Clinical page | Unknown admission | Go to `/ipd/00000000-0000-0000-0000-000000000001/clinical` | A "could not be loaded" message appears. No crash and no blank page. | As expected. Message: "The requested record was not found." | ✅ | OBS-IPDC-05 |

### B. Clinical Record (UI)

| TC ID | Area | Scenario | Steps | Expected Result | Actual Result | Result | Defect |
|---|---|---|---|---|---|---|---|
| TC-IPDC-B01 | Record | New record is prefilled | Doctor → P1 → Clinical Record (never saved) | Badge "Record not started". Age is prefilled from the date of birth, LMP and EDD from P1's active pregnancy, and family history with "Not significant". | As expected. | ✅ |  |
| TC-IPDC-B02 | Record | Save draft | Fill relative name and relation, add History, Diagnosis and Investigation chips → **Save record** | Success toast and badge "Record draft". After a page reload every value is kept, in the same order. | As expected. | ✅ |  |
| TC-IPDC-B03 | Record | EDD is calculated | Clear "EDD by LMP", keep the LMP → Save | EDD by LMP is saved as **LMP + 280 days**. | As expected (API). | ✅ |  |
| TC-IPDC-B04 | Record | EDD window | Set EDD by USG to LMP + 239 days → Save; then LMP + 301 days; then LMP + 240 and LMP + 300 | 239 and 301 are refused: "EDD by USG must be 240–300 days after the LMP." 240 and 300 save. | As expected (API). | ✅ |  |
| TC-IPDC-B05 | Record | LMP rules | LMP = tomorrow; then LMP = 11 months ago | Both are refused: "LMP must be a valid recent date, not in the future." (The limit is 10 months back.) | As expected (API). | ✅ |  |
| TC-IPDC-B06 | Record | Relative name | Relative name "Ravi123" → Save | "Relative name may contain only letters, spaces, apostrophes and hyphens." | As expected (API). | ✅ |  |
| TC-IPDC-B07 | Record | Chip minimum length | In Diagnosis type "A"; then type "Hb" | "A" cannot be added (minimum 2 characters). "Hb" is added, and later also shows in Settings → Clinical Lists. | As expected (UI). | ✅ |  |
| TC-IPDC-B08 | Record | Script and links blocked | Add `<script>alert(1)</script>` as a History chip and Save; then `http://example.com` | Refused with "Items must not contain script or HTML markup." / "Items must not contain links." Nothing is saved. | As expected (API). | ✅ |  |
| TC-IPDC-B09 | Record | Concurrent edit | Doctor A and Doctor B open P1's Clinical Record in two browsers → A changes a field and saves → B changes another field and saves | B gets "This clinical record was changed by someone else — reload it and try again." B's change is **not** saved; after a reload B sees A's change. | Two-browser UI run not done. A stale-version save through the API returns 409 with the expected message (see K02). | 🔶 |  |
| TC-IPDC-B10 | Record | Read-only for Nurse and Receptionist | Nurse opens P1 → Clinical Record; repeat as Receptionist | All fields are disabled, with no Save record or Finalize buttons. | As expected (UI). | ✅ |  |
| TC-IPDC-B11 | Record | Treating doctor | Compare P1's Discharge Card doctor with the admission's doctor | They are the same. The Clinical Record has no field to change the doctor. | As expected (UI). | ✅ |  |
| TC-IPDC-B12 | Finalize | Not before discharge | Doctor → P2 (admitted, has a diagnosis) → Clinical Record | Finalize… is disabled, with the hint "Finalize becomes available after the patient is discharged." | As expected (UI). | ✅ |  |
| TC-IPDC-B13 | Finalize | Needs a diagnosis | Remove every Diagnosis from P2 → Save → Receptionist discharges P2 (IPD & Beds) → Doctor reopens P2 | Finalize… is disabled, with the hint "Add at least one diagnosis to finalize." | As expected (UI). | ✅ |  |
| TC-IPDC-B14 | Finalize | Finalize | Add a Diagnosis → Save → **Finalize…** → confirm | A confirm dialog appears first. Afterwards the badge reads "Record finalized" and a banner says "Finalized *date* by *doctor name*". All fields are read-only, and IPD Patients shows "Finalized". | As expected. Banner: "Finalized 28 Nov 2026 14:27 by Doctor One …". | ✅ |  |
| TC-IPDC-B15 | Addendum | Add addendum | On finalized P2, type addendum text → **Add addendum** | It is listed with the author's name and time. The button is disabled while the box is empty, and text over 2,000 characters is refused. | As expected (UI). | ✅ |  |
| TC-IPDC-B16 | Finalize | Admission is locked after finalize | On P2 open Notes & Charts (every sub-tab) and Babies | There are no add, edit or delete buttons, except that **Documents still allows upload**. | As expected (UI). | ✅ |  |
| TC-IPDC-B17 | Cancelled | Cancelled admission is read-only | Receptionist cancels P3 → Doctor opens P3's clinical page | Everything is read-only, including Documents (no upload or delete). | As expected (UI). | ✅ |  |

### C. Notes & Charts (UI)

| TC ID | Area | Scenario | Steps | Expected Result | Actual Result | Result | Defect |
|---|---|---|---|---|---|---|---|
| TC-IPDC-C01 | Notes | Sub-tabs | P1 → Notes & Charts | 9 sub-tabs: Progress notes, PV notes, Nurse notes, Temperature chart, Monitoring chart, Drug chart, Investigations, Procedures, Documents. | As expected. | ✅ |  |
| TC-IPDC-C02 | Progress | Add a note | Doctor → Progress notes → time now, Seen by = Doctor One, 98.6 °F / pulse 88 / BP 120/80 / SpO2 98, one Complaint chip and one Instruction chip → Save | Saved and listed with the values. **Recorded by** is the signed-in doctor's real name, not "Clinic staff". | Note created through the API; list display and Recorded by checked in the UI. The UI entry form was not used. | 🔶 |  |
| TC-IPDC-C03 | Progress | Empty note | Save with only the time and Seen by | "Record at least one vital, finding or list item." | As expected (UI). | ✅ |  |
| TC-IPDC-C04 | Progress | Vital limits | Try each value alone: Temp 89.9 / 110.1; Pulse 19 / 251; BP systolic 49 / 261; diastolic 19 / 161; SpO2 49 / 101; then systolic 90 with diastolic 90 | Each is refused with its range message (e.g. "Temperature must be between 90.0 and 110.0 °F."), and the last one with "Diastolic BP must be lower than systolic BP." The boundary values 90.0, 110.0, 20, 250, 50, 260, 20, 160, 50 and 100 save. | As expected (API). | ✅ |  |
| TC-IPDC-C05 | Notes | Entry time window | Add a note dated (a) 10 minutes in the future, (b) 2 days before admission, (c) on discharged P2, 2 hours after discharge | (a) "The entry time cannot be in the future." (b) "The entry time is before this admission." (c) "The entry time is after the patient was discharged." Up to 1 day before admission and up to 1 hour after discharge are accepted. | As expected (API). A note within 1 hour after discharge is accepted. | ✅ |  |
| TC-IPDC-C06 | Progress | Edit and delete | Edit the C02 note (change the pulse) → Save; then **Delete** | The edit is saved. Delete asks for confirmation first; the note then disappears from the list. It is a soft delete: the row stays in the DB with `IsDeleted = 1` (Appendix C). | Edit, delete and hiding of the deleted row pass through the API. UI Edit/Delete and the DB `IsDeleted` flag not checked. | 🔶 |  |
| TC-IPDC-C07 | Permissions | Nurse sees doctor notes read-only | Nurse → Progress notes, PV notes, Investigations, Procedures | The lists are visible, with no Add, Edit or Delete. | As expected. | ✅ |  |
| TC-IPDC-C08 | Nurse notes | Add a nurse note | Nurse → Nurse notes → pick a Sister → note text → Save | Saved, with **Recorded by** = the nurse's name. An empty note gives "Note is required."; over 2,000 characters is refused. | As expected (UI). Empty-note message reads "Sister and note are required." | ✅ | OBS-IPDC-05 |
| TC-IPDC-C09 | Temperature | Chart and trend | Nurse adds 99.0 °F and then 100.2 °F at different times | Both are listed, and a trend chart appears once there are 2 readings. 89.9 and 110.1 are refused. | As expected; the trend chart appears. | ✅ |  |
| TC-IPDC-C10 | Monitoring | Add an entry | Nurse adds BP 118/76, pulse 84, bleeding "Minimal", urine 300 ml, SpO2 99 | Saved. Saving with no measurement gives "Record at least one measurement."; urine 5001 gives "Urine output must be between 0 and 5000 ml." | As expected (API). | ✅ |  |
| TC-IPDC-C11 | Drug chart | Pick from the medicine master | Nurse → Drug chart → type part of a medicine in the Medicines master → pick it → dose and route → Save | Saved with the **master's** medicine name. | No suggestions and no error in the drug chart. `GET /api/medicines/autocomplete?name=Dolo&limit=8` (also `Para`) returns 500 after about 31 s. | ❌ | DEF-IPDC-01 |
| TC-IPDC-C12 | Drug chart | Free-text drug | Type a drug that is not in the master → Save | Saved with the typed name. | Saved and validated through the API; list display checked in the UI. The UI entry form was not used. | 🔶 |  |
| TC-IPDC-C13 | PV notes | Add a PV note | Doctor → PV notes → Cervical os "4 cm", Station "-1", Membranes "Intact" → Save | Saved. With every finding empty: "Record at least one finding." | Saved and validated through the API; list display checked in the UI. The UI entry form was not used. | 🔶 |  |
| TC-IPDC-C14 | Investigations | Result set | Doctor → Investigations → Hb 11.2, Platelets 2.1 lakh, Other "HIV" = Non-reactive → Save; then edit the set and change Hb | Saved. The edit replaces the set's values, and the old Hb no longer shows. Adding the same test twice gives "Each test can appear only once in a set."; Other without a name gives "Name the test." | Saved and validated through the API; list display checked in the UI. The UI entry form was not used. | 🔶 | OBS-IPDC-02 |
| TC-IPDC-C15 | Procedures | Add a procedure | Doctor → Procedures → Procedure done "LSCS", Surgeon, Assistant and Anaesthetist chips, notes → Save | Saved. Without a Procedure done item: "Record at least one procedure." | Saved and validated through the API; list display checked in the UI. The UI entry form was not used. | 🔶 |  |
| TC-IPDC-C16 | Permissions | Receptionist is read-only | Receptionist → every sub-tab except Documents | Read-only lists, with no Add, Edit or Delete. | As expected. | ✅ |  |
| TC-IPDC-C17 | Lists | New value from a chip | Nurse types a new Sister name "Sister Test" in the Sister field and adds it | It is accepted and remembered: it appears in the Sister list for the next entry and in Settings → Clinical Lists (Sister). | As expected. | ✅ |  |
| TC-IPDC-C18 | Data reuse | Sub-tab reuse | Open each sub-tab once, then switch back with Network open | A visited sub-tab sends no repeated `/api` request. | As expected. | ✅ |  |

### D. Babies and birth certificates (UI)

| TC ID | Area | Scenario | Steps | Expected Result | Actual Result | Result | Defect |
|---|---|---|---|---|---|---|---|
| TC-IPDC-D01 | Babies | First baby closes the pregnancy | Doctor → P1 → Babies → **+ Add baby**: Female, born today 06:15, 2850 g, Normal, MCTS 123456789012, On card ✔, close pregnancy ✔ → Save | Baby #1 is listed with Certificate "Not issued". P1's pregnancy now shows **Delivered**, and P1 no longer appears in the EDD Overdue list. | As expected (UI): pregnancy closed as Delivered and P1 is not in EDD Overdue. | ✅ |  |
| TC-IPDC-D02 | Babies | Twin | Add Baby 2: Male, 06:18, 2600 g, Normal, On card ✔ | Listed as #2. | As expected (UI). | ✅ |  |
| TC-IPDC-D03 | Babies | Weight limits | Try 299 g and 6501 g; then 300 g and 6500 g (delete these test babies afterwards) | 299 and 6501 give "Birth weight must be between 300 and 6500 grams." 300 and 6500 save. | As expected (API). | ✅ |  |
| TC-IPDC-D04 | Babies | MCTS number | Try "12AB34"; then 21 digits; then leave it blank | "12AB34" gives "MCTS number may contain digits only."; 21 digits are refused; blank is allowed. | As expected (API). | ✅ |  |
| TC-IPDC-D05 | Babies | Sex options | Open the Add baby form | Only Male and Female are offered. | As expected. | ✅ |  |
| TC-IPDC-D06 | Babies | Birth time window | Birth time 3 days before admission; then tomorrow | Both are refused (before this admission / in the future). Up to **48 hours** before admission is accepted. | As expected (API). | ✅ |  |
| TC-IPDC-D07 | Certificate | Issue and print | Receptionist → P1 → Babies → **Certificate** on Baby 1 | The number is issued first, then the print page opens showing `BC-2026-0001` (or the clinic's next free 2026 number). The table now shows that number. | Number issued through the API as Receptionist; print page checked (BC number, birth time correct in IST). The Certificate button flow was not clicked. | 🔶 |  |
| TC-IPDC-D08 | Certificate | Print all | Click **Print all certificates** | Prints every live baby with On card ✔. Baby 2 gets the next number; Baby 1 keeps its own. | Numbers issued through the API as Receptionist; print page checked. The Print all button flow was not clicked. | 🔶 |  |
| TC-IPDC-D09 | Certificate | A reprint keeps the number | Click Certificate on Baby 1 again | The same number as before. No new number is used. | As expected. | ✅ |  |
| TC-IPDC-D10 | Permissions | Nurse has no baby actions | Nurse → P1 → Babies | The list is visible, but there are no Certificate, Print all, Add, Edit or Delete buttons. | As expected. | ✅ |  |
| TC-IPDC-D11 | Certificate | Certified facts are locked | Doctor → Edit Baby 1 → change the weight → Save; then change only the MCTS → Save | The weight change is refused: "Birth certificate BC-… has been issued for this baby — a Clinic Admin must void it before sex, date, time, weight or mode of birth can change." The MCTS-only change saves. | As expected. | ✅ |  |
| TC-IPDC-D12 | Babies | Delete | Look at a certified row; then delete an uncertified test baby | A certified row has **no** Delete button. For the uncertified baby, Delete asks for confirmation, then the baby is removed from the table, the card and the registers. | Certified row has no Delete. UI Delete of an uncertified baby (and its confirm dialog) was not clicked. | 🔶 |  |
| TC-IPDC-D13 | Void | Clinic Admin voids | Clinic Admin → **Void cert.** on Baby 1 → leave the reason empty; then reason "Wrong weight" → Void → then print Baby 1 again | Void is disabled while the reason is empty. After voiding, the column shows "Not issued" and the weight can be edited. Printing again issues a **new** number (e.g. `BC-2026-0003`), and the voided number never reappears. | As expected. | ✅ |  |
| TC-IPDC-D14 | Permissions | Void is Clinic Admin only | Doctor and Receptionist → Babies | No "Void cert." button. | As expected. | ✅ |  |
| TC-IPDC-D15 | Still birth | No certificate | P4 → add a baby with mode **Still birth** | Certificate column reads "Not applicable", with no Certificate button. It is not included in Print all. | As expected. | ✅ |  |
| TC-IPDC-D16 | Certificate | Printed content | Inspect a printed certificate | Clinic letterhead; mother's name and age; the baby's sex, date and time of birth, weight and mode of birth; the certificate number; and the doctor's signature block. The doctor's name is neither doubled ("Dr. Dr. Rao") nor cut short ("ao"). | Mode of birth is not printed. Letterhead and signature block are correct. | ❌ | DEF-IPDC-06 |

### E. Discharge Card, Discharge Pack and print (UI)

| TC ID | Area | Scenario | Steps | Expected Result | Actual Result | Result | Defect |
|---|---|---|---|---|---|---|---|
| TC-IPDC-E01 | Card | Default card type | Open Discharge Card on P1 (has babies) and on P2 (no babies) | P1 opens on **Delivery**, P2 on **Normal**. | P1 (has babies) opens on Normal. The API without `type` correctly returns Delivery. | ❌ | DEF-IPDC-07 |
| TC-IPDC-E02 | Card | Toggle without re-querying | On P1 click Delivery → Normal → Delivery with Network open | Each type loads at most once. Going back to a type already shown sends no request. | As expected. | ✅ |  |
| TC-IPDC-E03 | Card | Content and order | Compare P2's Normal card with its Clinical Record | Sections follow the spec §4 print order. **Empty sections are left out** (no empty headings). Patient details, admission and discharge dates, and Type of discharge (when entered) are shown. | Empty sections are omitted. The spec §4 print order was not compared. | 🔶 |  |
| TC-IPDC-E04 | Card | Child details on the Delivery card | P1 Delivery card; then untick On card for Baby 2 and reopen | "Child details" lists **Baby 1** and **Baby 2**, each with sex, weight in grams, date and time of birth, and mode. A baby with On card unticked is not listed. | As expected. | ✅ |  |
| TC-IPDC-E05 | Card | Investigation values | P1 card after C14 | An investigation values table appears **after** the card body. | As expected. | ✅ |  |
| TC-IPDC-E06 | Card | Print card | **Print card** | `/ipd/discharge-card-print` opens with the clinic letterhead, the clinic's print margins and the doctor's signature block. | Print page opens with letterhead and signature block. Print margins not checked visually. | 🔶 |  |
| TC-IPDC-E07 | Pack | Default ticks | Print tab on P1, in a clinic that never saved defaults | Card, Clinical notes, Investigations and Procedures are ticked; the rest are not. | As expected. | ✅ |  |
| TC-IPDC-E08 | Pack | Sections and date range | Also tick Nurse notes and Temperature chart, and set a date range covering only part of the stay → **Print discharge pack** | Only the ticked sections print, and entries outside the range are left out. | Print URL carries the ticked sections (`sections=111`). Date-range filtering verified through the API only (K26). | 🔶 |  |
| TC-IPDC-E09 | Pack | Nothing ticked | Untick every section | Print discharge pack is disabled. | As expected. | ✅ |  |
| TC-IPDC-E10 | Pack | Save clinic default | Clinic Admin → tick Card and Drug chart only → **Save ticks as clinic default** → Doctor opens the Print tab of another admission | The Doctor's Print tab starts with Card and Drug chart ticked. Non-admins never see the Save button. | Checked as Clinic Admin on another admission; non-admins see no Save button. A Doctor opening the Print tab after the save was not checked. | 🔶 |  |
| TC-IPDC-E11 | Permissions | Care team can print | Nurse and Receptionist → Discharge Card and Print tabs | Both can view and print the card and the pack. | As expected. | ✅ |  |

### F. IPD Registers (UI)

| TC ID | Area | Scenario | Steps | Expected Result | Actual Result | Result | Defect |
|---|---|---|---|---|---|---|---|
| TC-IPDC-F01 | Registers | Before Generate | Open IPD Registers | "Choose a date range and click Generate." No data request has been sent yet. | As expected. | ✅ |  |
| TC-IPDC-F02 | Registers | Admissions | Choose a range covering the test admissions → **Generate** | The Admissions tab lists Admission, Patient, Doctor, Admitted, Discharged and Status, with summary cards including "Still admitted". | Columns and cards as expected. Cancelled admissions are left out of the register too. | ✅ | DEF-IPDC-05 |
| TC-IPDC-F03 | Registers | Delivered patients | Delivered patients tab | **One row per baby** (P1 has 2), with Name, Age, Phone, Address, MCTS, Date, Time, Weight, Mode, Sex and Cert. No. | As expected. | ✅ |  |
| TC-IPDC-F04 | Registers | Births by gender | Births by gender tab | Live and still births per sex, with totals, matching the Delivered rows. P4's still birth is counted under still births. | As expected. | ✅ |  |
| TC-IPDC-F05 | Registers | Deliveries by type | Deliveries by type tab | Births and deliveries per mode of birth. P1's twins count as 2 births and 1 delivery. | As expected. | ✅ |  |
| TC-IPDC-F06 | Registers | Fetch once | With Network open: Generate once, then switch through all 4 tabs | Only Generate sends requests (admissions + deliveries). Switching tabs sends **none**. | As expected. | ✅ |  |
| TC-IPDC-F07 | Registers | Billing off | In the billing-off clinic → `/ipd/registers` → Generate | Works; the page is not behind the billing gate. | No billing-off clinic available; billing settings were not changed. | ⛔ |  |
| TC-IPDC-F08 | Registers | Range rules | A range over 366 days; then a start after the end | "Choose a range of at most 366 days." / "The start date must be before the end date." | Both refused. Second message reads "The end date must be on or after the start date." | ✅ | OBS-IPDC-05 |
| TC-IPDC-F09 | Permissions | Roles | Nurse, Receptionist, Doctor and Clinic Admin each open the page and Generate | All can. | Doctor checked in the UI; other roles through the API reads. | ✅ |  |

### G. Clinical Lists settings (UI)

| TC ID | Area | Scenario | Steps | Expected Result | Actual Result | Result | Defect |
|---|---|---|---|---|---|---|---|
| TC-IPDC-G01 | Lists | Open | Clinic Admin → Settings → Clinical Lists → pick each list type | Values are listed. System defaults have no Delete button. | As expected. | ✅ |  |
| TC-IPDC-G02 | Lists | Add | Pick "Sister" → type "Sister Two" → **+ Add**; then type "A" | "Sister Two" is added. With "A", + Add is disabled (minimum 2 characters). | As expected. | ✅ |  |
| TC-IPDC-G03 | Lists | No duplicates | In Investigation add "hb" (the default "Hb" already exists) | No second entry is created; the existing value is reused. | As expected. | ✅ |  |
| TC-IPDC-G04 | Lists | Delete own value | Delete "Sister Two" | A confirmation is asked first, then the value is removed. Entries that already used it keep their text. | As expected. | ✅ |  |
| TC-IPDC-G05 | Permissions | Not for other roles | Doctor and Nurse | No Clinical Lists menu item. A delete attempt through the API is refused (see I06/I08). | As expected. | ✅ |  |

### H. Documents (UI)

| TC ID | Area | Scenario | Steps | Expected Result | Actual Result | Result | Defect |
|---|---|---|---|---|---|---|---|
| TC-IPDC-H01 | Documents | Upload a PDF | Nurse → P1 → Notes & Charts → Documents → choose the PDF, name "USG report" → Upload | Listed with name, date and uploader. **Download** returns the same file. | As expected. | ✅ |  |
| TC-IPDC-H02 | Documents | JPG and PNG | Upload each | Both are accepted and download correctly. | Upload accepted. Download of the JPG and PNG was not checked separately. | 🔶 |  |
| TC-IPDC-H03 | Documents | Fake PDF | Upload `fake.pdf` (a renamed .exe or .txt) | Refused: "The file's contents do not match its type — upload a real PDF, JPG or PNG." | As expected. | ✅ |  |
| TC-IPDC-H04 | Documents | Other file types | Upload the `.docx` | Refused: "Only PDF, JPG and PNG files can be uploaded." | As expected. | ✅ |  |
| TC-IPDC-H05 | Documents | Too big | Upload the PDF over 10 MB | Refused, and nothing is listed. | As expected. | ✅ |  |
| TC-IPDC-H06 | Permissions | Who can delete | Nurse and Receptionist look for Delete; then Doctor → Delete | Nurse and Receptionist have no Delete button. Doctor: a confirmation is asked first, then the document is removed from the list. | As expected. | ✅ |  |
| TC-IPDC-H07 | Locking | After finalize and on cancel | Upload on P2 (finalized); then open P3 (cancelled) | P2: the upload works. P3: no upload control (the API refuses with 409, see K10). | As expected. | ✅ |  |

### I. API — authorization

| TC ID | Area | Scenario | Steps | Expected Result | Actual Result | Result | Defect |
|---|---|---|---|---|---|---|---|
| TC-IPDC-I01 | API auth | No token | Call `GET /api/ipd-registrations/{reg}/clinical-record` without `Authorization` | **401**. | As expected (API). | ✅ |  |
| TC-IPDC-I02 | API auth | Nurse can read everything | Nurse token: GET clinical-record, discharge-card, `discharge-pack?sections=15`, notes/clinical, pv, procedure, lab, nursing, temperature, monitoring, medication, babies, documents, `ipd-clinical-reports/admissions?currentlyAdmitted=true`, deliveries (any 30-day range), obstetric/history-lookup, clinic-settings/discharge-pack-defaults | All **200**. | As expected (API). | ✅ |  |
| TC-IPDC-I03 | API auth | Nurse blocked from doctor writes | Nurse token: PUT clinical-record; POST finalize; POST addenda; POST / PUT / DELETE on notes/clinical, notes/pv, notes/procedure, notes/lab | All **403**, and nothing changes. | As expected (API). | ✅ |  |
| TC-IPDC-I04 | API auth | Nurse nursing writes | Nurse token: POST notes/nursing, temperature, monitoring and medication; then PUT and DELETE one of each | **201** / **200** / **204**. | As expected (API). | ✅ |  |
| TC-IPDC-I05 | API auth | Nurse: babies and certificates | Nurse token: POST babies; PUT and DELETE `babies/{babyId}`; POST `babies/{babyId}/certificate`; POST `…/certificate/void` | All **403**. | As expected (API). | ✅ |  |
| TC-IPDC-I06 | API auth | Nurse: documents and lists | Nurse token: POST documents; GET `documents/{documentId}/content`; DELETE `documents/{documentId}`; POST obstetric/history-lookup; DELETE `obstetric/history-lookup/{id}`; PUT discharge-pack-defaults | 201, 200, **403**, 200, **403**, **403**. | As expected (API). | ✅ |  |
| TC-IPDC-I07 | API auth | Receptionist | Receptionist token: every I02 read; POST notes/nursing; POST notes/clinical; POST babies; POST certificate; POST void; POST documents; DELETE document; POST history-lookup | Reads **200**; nursing **403**; clinical **403**; babies **403**; certificate **200**; void **403**; documents upload **201**; document delete **403**; history-lookup POST **403**. | As expected (API). | ✅ |  |
| TC-IPDC-I08 | API auth | Doctor | Doctor token: the writes from I03–I05; DELETE document; POST void; DELETE history-lookup; PUT discharge-pack-defaults | Writes allowed (200/201/204), certificate **200**, document delete **204**. Void, history-lookup delete and the pack-defaults PUT are **403**. | As expected (API). | ✅ |  |
| TC-IPDC-I09 | API auth | Clinic Admin | Clinic Admin token: all of the above | Everything is allowed, including void, history-lookup delete and the pack-defaults PUT. | As expected (API). | ✅ |  |
| TC-IPDC-I10 | API auth | Clinic Manager (optional) | Clinic Manager token: same as I08 | Same as Doctor: void, history-lookup delete and the pack-defaults PUT are **403**. | As expected (API). | ✅ |  |
| TC-IPDC-I11 | API auth | Author cannot be forged | Doctor token: POST notes/nursing with extra JSON `"recordedByName": "Someone Else"` and `"recordedByUserId": "<another user id>"` | **201**. The response and the list show the **signed-in** doctor's name; the extra fields are ignored. | As expected (API). | ✅ |  |
| TC-IPDC-I12 | API auth | Clinic comes only from the header | Clinic One header, POST any note with extra JSON `"applicationId": "<Clinic 4 id>"` | Saved under Clinic One only; it cannot be seen from Clinic 4. | As expected (API). | ✅ |  |

### J. API — validation (400)

| TC ID | Area | Scenario | Steps | Expected Result | Actual Result | Result | Defect |
|---|---|---|---|---|---|---|---|
| TC-IPDC-J01 | Temperature | Limits | POST notes/temperature with `temperatureF` 89.9, 110.1, 90.0, 110.0 | 89.9 and 110.1 → **400** "Temperature must be between 90.0 and 110.0 °F."; 90.0 and 110.0 → 201. | As expected (API). | ✅ |  |
| TC-IPDC-J02 | Progress | Vitals | POST notes/clinical with each value alone: pulse 19 / 251, systolic 49 / 261, diastolic 19 / 161, SpO2 49 / 101; then systolic 90 + diastolic 90 | Each is **400** with its range message; the last gives "Diastolic BP must be lower than systolic BP." | As expected (API). | ✅ |  |
| TC-IPDC-J03 | Progress | Lists | POST notes/clinical (a) with no vitals, findings or items; (b) with 31 items in one section; (c) with section 15 (Procedure done); (d) with an item value of 257 characters | **400** each: (a) "Record at least one vital, finding or list item." (b) "A list can hold at most 30 items." (c) "This list is not part of a progress note." (d) a length message. | As expected (API). | ✅ |  |
| TC-IPDC-J04 | Monitoring | Rules | POST notes/monitoring (a) with no measurement; (b) urine −1 and 5001; (c) bleeding of 101 characters; (d) other of 501 characters | All **400**. | As expected (API). | ✅ |  |
| TC-IPDC-J05 | Nurse note | Rules | POST notes/nursing with (a) an empty note; (b) a 2,001-character note; (c) an empty sisterName; (d) a 151-character sisterName | All **400** (e.g. "Note is required.", "Sister is required."). | As expected (API). | ✅ |  |
| TC-IPDC-J06 | PV note | Rules | POST notes/pv with (a) every finding empty; (b) cervicalOs of 51 characters; (c) others of 1,001 characters | All **400**; (a) gives "Record at least one finding." | As expected (API). | ✅ |  |
| TC-IPDC-J07 | Drug chart | Rules | POST notes/medication with (a) an empty drugName; (b) a 51-character route; (c) a `medicineId` that belongs to **Clinic 4** | All **400**; (c) gives "The selected medicine was not found." | As expected (API). (c) tested with a medicine owned by Clinic 4; global medicines are accepted by design. | ✅ |  |
| TC-IPDC-J08 | Lab | Rules | POST notes/lab with (a) every value empty; (b) the same `testCode` twice; (c) `testCode` 99 (Other) with no testName; (d) 41 values; (e) a 101-character value | All **400**: (a) "Enter at least one result." (b) "Each test can appear only once in a set." (c) "Name the test." (d) "A set can hold at most 40 values." | As expected (API). | ✅ |  |
| TC-IPDC-J09 | Procedure | Rules | POST notes/procedure (a) with no item in section 15; (b) with notes of 4,001 characters | **400**: (a) "Record at least one procedure." | As expected (API). | ✅ |  |
| TC-IPDC-J10 | Record | Fields | PUT clinical-record with (a) patientAgeYears 121; (b) relativeName "Ravi123"; (c) LMP tomorrow; (d) eddByLmp = LMP + 239 days; (e) rowVersion "not-base64!" | All **400** ("RowVersion is not valid." for e). LMP + 240 and LMP + 300 → 200. | As expected (API). | ✅ | OBS-IPDC-03 |
| TC-IPDC-J11 | Record | Items | PUT clinical-record with (a) section 26 (Sister); (b) 31 items in one section; (c) a 257-character item; (d) `<script>` in an item | All **400**: (a) "This list is not part of the clinical record." (b) "A section can hold at most 30 items." | As expected (API). | ✅ | OBS-IPDC-03 |
| TC-IPDC-J12 | Addendum | Rules | POST addenda on a finalized record with (a) empty text; (b) 2,001 characters; (c) `http://x.com` in the text | All **400**. | As expected (API). | ✅ |  |
| TC-IPDC-J13 | Babies | Rules | POST babies with (a) weightGrams 299 and 6501; (b) sex 3 (Other); (c) mctsNumber "12AB"; (d) 21 digits; (e) modeOfBirth 7 | All **400** ("Sex must be Male or Female.", "MCTS number may contain digits only."). Weights 300 and 6500 → 201. | As expected (API). | ✅ |  |
| TC-IPDC-J14 | Void | Reason | POST void with (a) an empty reason; (b) 251 characters; (c) `<b>x</b>` | All **400** ("Give a reason for voiding the certificate."). | (a), (b) → 400. (c) `<b>x</b>` → 204 and the certificate was voided. | ❌ | DEF-IPDC-08 |
| TC-IPDC-J15 | Registers | Ranges | (a) admissions `?currentlyAdmitted=false` with no dates; (b) a 367-day range; (c) fromUtc ≥ toUtc; (d) deliveries with a 367-day range | All **400**. | As expected (API). | ✅ |  |
| TC-IPDC-J16 | Card and pack | Parameters | (a) `discharge-card?type=3`; (b) `discharge-pack?sections=0`; (c) `sections=512`; (d) fromUtc ≥ toUtc; (e) PUT discharge-pack-defaults `{"sections":1024}` | All **400**: (b, c) "Choose at least one valid section to print."; (e) "Unknown discharge-pack section." | All 400. (c) message is "The value '512' is invalid." | ✅ | OBS-IPDC-06 |
| TC-IPDC-J17 | Master lists | Add value | POST history-lookup with values "a", 257 characters, `<b>x</b>` and `http://x.com`; then "Hb" | The first four → **400**; "Hb" → 200. | `<b>x</b>` → 200 and saved to the list. The other values behave as expected. | ❌ | DEF-IPDC-08 |
| TC-IPDC-J18 | Documents | Upload rules | POST documents (a) with no file; (b) a 0-byte file; (c) the >10 MB PDF; (d) the `.docx`; (e) `fake.pdf`; (f) a displayName of 151 characters | (a, b, d, e, f) **400**. (c) **400 or 413**, never 201. (e) gives the "contents do not match its type" message. | As expected (API). | ✅ |  |
| TC-IPDC-J19 | Entry time | Window | POST notes/nursing with recordedAt (a) now + 10 minutes; (b) admission − 2 days; (c) on a discharged admission, discharge + 2 hours. Then POST babies with birthDateTime = admission − 3 days | All **400**, with the three "entry time" messages. Admission − 23 hours (notes) and admission − 47 hours (babies) → 201. | As expected (API). | ✅ |  |
| TC-IPDC-J20 | Injection | Text fields | POST notes/nursing with note `<img src=x onerror=alert(1)>`; then `javascript:alert(1)` | **400** "Note must not contain script or HTML markup." | As expected (API). | ✅ |  |

### K. API — business rules and locking

| TC ID | Area | Scenario | Steps | Expected Result | Actual Result | Result | Defect |
|---|---|---|---|---|---|---|---|
| TC-IPDC-K01 | Record | New record | GET clinical-record on an admission with no record | **200** with `isNew: true` and the LMP, EDD and age prefilled. Nothing is stored until the first PUT. | As expected (API). | ✅ |  |
| TC-IPDC-K02 | Record | Stale version | GET → PUT (note the new rowVersion) → PUT again with the **old** rowVersion | **409** "This clinical record was changed by someone else — reload it and try again." | As expected (API). | ✅ |  |
| TC-IPDC-K03 | Record | Two first saves | On a fresh admission, send two PUTs with `rowVersion: null` (two tabs or tokens) | One is 200. The other is **409** "A clinical record was already saved for this admission by someone else — reload it and try again." | As expected (API). | ✅ |  |
| TC-IPDC-K04 | Finalize | Before discharge | POST finalize on an admitted patient | **409** "Discharge the patient before finalizing the clinical record." | As expected (API). | ✅ |  |
| TC-IPDC-K05 | Finalize | No diagnosis | Discharged, no section-8 items → POST finalize | **409** "Record at least one diagnosis before finalizing the clinical record." | As expected (API). | ✅ |  |
| TC-IPDC-K06 | Finalize | No version | POST finalize with `{"rowVersion": null}` | **400** "Save the clinical record before finalizing it." | As expected (API). | ✅ |  |
| TC-IPDC-K07 | Finalize | Locks the record | After finalizing → PUT clinical-record | **409** "The clinical record is finalized. Add an addendum instead." | As expected (API). | ✅ |  |
| TC-IPDC-K08 | Finalize | Locks notes and babies | After finalizing → POST any note; PUT or DELETE an existing note; POST babies | **409** "The clinical record is finalized, so this admission is locked. Add an addendum to the clinical record instead." | As expected (API). | ✅ |  |
| TC-IPDC-K09 | Addendum | Timing | POST addenda on a draft record; then on a finalized record | Draft → **409** "Addenda can only be added to a finalized clinical record — edit the draft instead." Finalized → **201**, and it is listed in GET clinical-record `addenda`. | As expected (API). | ✅ |  |
| TC-IPDC-K10 | Cancelled | Everything read-only | On cancelled P3: PUT clinical-record, POST a note, POST babies, POST documents | All **409** "This admission was cancelled — its clinical record is read-only." | As expected (API). | ✅ |  |
| TC-IPDC-K11 | Documents | After finalize | On finalized P2: POST documents | **201** (outside reports arrive late). | As expected (API). | ✅ |  |
| TC-IPDC-K12 | Certificate | Still birth | POST certificate for P4's still-birth baby | **409** "A birth certificate cannot be issued for a still birth." No number is used (the next live baby gets the next number in sequence). | As expected (API). | ✅ |  |
| TC-IPDC-K13 | Certificate | Reprint is idempotent | POST certificate twice for the same baby | Both **200** with the **same** `certificateNumber`. | As expected (API). | ✅ |  |
| TC-IPDC-K14 | Certificate | Void without a certificate | POST void on a baby with no certificate | **409** "No birth certificate has been issued for this baby." | As expected (API). | ✅ |  |
| TC-IPDC-K15 | Babies | At most 9 | POST babies 10 times on one test admission | The 10th is **409** "An admission can have at most 9 baby records." (Delete the test babies afterwards.) | The 10th add is 409 as expected. But after deleting all of them (the clean-up step) the next add is still 409: deleted babies count toward the limit. | ❌ | DEF-IPDC-02 |
| TC-IPDC-K16 | Babies | Certified facts locked | On a certified baby: PUT with a new weight; then PUT changing only mctsNumber / printOnCard | Weight → **409** "…a Clinic Admin must void it before sex, date, time, weight or mode of birth can change." MCTS / printOnCard → **200**. | As expected (API). | ✅ |  |
| TC-IPDC-K17 | Babies | Delete a certified baby | DELETE a certified baby | **409** "Birth certificate … has been issued for this baby — void it before deleting the record." | As expected (API). | ✅ |  |
| TC-IPDC-K18 | Certificate | Numbering | Note the last number → void it → issue again; then issue the first certificate in Clinic 4 | The reissue gets the **next** number (gaps are fine, and the voided number is never reused). Clinic 4 has its own sequence starting at `BC-2026-0001`. | Voided numbers are never reused (0001 → 0003 → 0004). Clinic 4 sequence not tested: admission there returns 409 "Configure IPD room billing settings…" and settings were not changed. | 🔶 |  |
| TC-IPDC-K19 | Delete | Soft delete is hidden | DELETE notes/nursing/{noteId} → GET list → PUT the same id → DELETE again | Delete **204**; the list no longer includes it; the PUT is **404**; the second DELETE is **404**. | As expected (API). | ✅ |  |
| TC-IPDC-K20 | Lab | Replace and delete a set | PUT notes/lab/{resultSetId} with new values → GET; then DELETE the set → GET | Only the new values come back. After DELETE (**204**) the set is gone from the list. | As expected (API). | ✅ |  |
| TC-IPDC-K21 | Isolation | Entry from another admission | PUT `notes/nursing/{P1 noteId}` using **P2's** `{reg}` in the URL | **404**, and P1's note is unchanged. | As expected (API). | ✅ |  |
| TC-IPDC-K22 | Isolation | Document from another admission | GET `documents/{P1 documentId}/content` using P2's `{reg}` | **404**. | As expected (API). | ✅ |  |
| TC-IPDC-K23 | Master lists | Delete rules | Clinic Admin: DELETE a system-default id (from GET history-lookup); then the clinic's own value; then the same id again | Default → **404**; own → **204**; again → **404**. | As expected (API). | ✅ |  |
| TC-IPDC-K24 | Pregnancy | Closing the pregnancy | On a pregnant patient's admission, POST the first baby with `closePregnancyTenure: true`; on another, POST with `false` | `true` → the mother's active pregnancy closes as **Delivered**. `false` → the pregnancy stays active. A later baby on the same admission changes nothing. | As expected (API). | ✅ |  |
| TC-IPDC-K25 | Pack | Defaults and sections | PUT discharge-pack-defaults `{"sections":257}` → GET; then GET `discharge-pack?sections=257` *(corrected in fix round 1; QA run 1 used 258 = Clinical notes + Drug chart, see OBS-IPDC-07)* | GET returns 257. The pack has only the card and the drug chart filled in; the other sections are empty or null. | As expected. 258 is Clinical notes + Drug chart; card + drug chart is 257 (error in the test case). | ✅ | OBS-IPDC-07 |
| TC-IPDC-K26 | Pack | Date range | GET discharge-pack with fromUtc/toUtc covering only part of the stay | Only entries inside [fromUtc, toUtc) are returned. | As expected (API). | ✅ |  |
| TC-IPDC-K27 | Author | Fallback name (optional; needs Auth stopped) | Stop the Auth service → POST notes/nursing → start Auth → POST another | The first note saves (**201**) with `recordedByName` "Clinic staff". The second has the real name. An "Staff directory lookup failed / unreachable" warning appears in ApiErrorLogs. | Not run: needs the Auth service stopped. | ⚪ |  |

### L. Clinic isolation (every table carries the clinic)

| TC ID | Area | Scenario | Steps | Expected Result | Actual Result | Result | Defect |
|---|---|---|---|---|---|---|---|
| TC-IPDC-L01 | Isolation | Reads across clinics | As the user in **both** clinics: header = Clinic 4, `{reg}` = P1 (Clinic One) → GET clinical-record, every notes/*, babies, documents, discharge-card, discharge-pack | Every call is **404**, with no data in any response. | Clinical record, card, pack and document content → 404. The 8 notes lists, babies and documents → 200 `[]`. No data returned. (Second clinic used: Clinic 2.) | ❌ | DEF-IPDC-09 |
| TC-IPDC-L02 | Isolation | Writes across clinics | Same header and `{reg}` → PUT clinical-record, POST a nursing note, POST babies, POST documents | All **404**. Nothing is created in either clinic. | As expected (API; second clinic used: Clinic 2). | ✅ |  |
| TC-IPDC-L03 | Isolation | Not a member | As the Clinic-One-only user, send header = Clinic 4 to any endpoint | **403**. | As expected (API). | ✅ |  |
| TC-IPDC-L04 | Isolation | Registers | Generate the registers in Clinic 4 (UI or API) for the same range | No Clinic One admissions or babies appear. | As expected (API). | ✅ |  |
| TC-IPDC-L05 | Isolation | Master lists | GET history-lookup in Clinic 4 | Clinic One's own values (e.g. "Sister Test" from C17) are **absent**. System defaults appear in both clinics. | As expected (API). | ✅ |  |
| TC-IPDC-L06 | Isolation | Deleting another clinic's value | As Clinic 4's admin, DELETE Clinic One's "Sister Test" id with header = Clinic 4 | **404**, and the value still exists in Clinic One. | As expected (API). | ✅ |  |
| TC-IPDC-L07 | Isolation | Database check | Run the query in Appendix C | Every count is **0**: no child row belongs to a different clinic from its parent. | Not run: no database access. | ⚪ |  |

### M. Logging (definition of done)

| TC ID | Area | Scenario | Steps | Expected Result | Actual Result | Result | Defect |
|---|---|---|---|---|---|---|---|
| TC-IPDC-M01 | Logging | Action rows appear | After the run: Admin portal → **Log Explorer** (`/logs`) → App · Actions → today | Rows exist for each action exercised, under the names in Appendix D. Each row shows success or failure and carries identifiers (`ipdRegistrationId`, plus `noteId`, `babyId` or `documentId` where relevant). | Not run: Admin portal Log Explorer not accessed. | ⚪ |  |
| TC-IPDC-M02 | Logging | Nothing sensitive is logged | Open a few rows of each kind (record save, notes, baby, certificate, document) | **No** patient names, note or addendum text, diagnoses, phone numbers, addresses, MCTS numbers, file names, tokens or request bodies. Identifiers only. | Not run: Admin portal Log Explorer not accessed. | ⚪ |  |
| TC-IPDC-M03 | Logging | Failures are visible | Find the 403 and 409 calls from sections I and K | They appear as failed requests (ApiRequestLogs) with status and path, and with no body. | Not run: Admin portal Log Explorer not accessed. | ⚪ |  |

### N. Regression (existing features this change touches)

| TC ID | Area | Scenario | Steps | Expected Result | Actual Result | Result | Defect |
|---|---|---|---|---|---|---|---|
| TC-IPDC-N01 | Regression | Nurse still can't use reception or clinical actions | Nurse token: the discharge call the IPD & Beds Discharge button makes (copy it from Network as Receptionist), create an IPD registration, list the OPD queue | All **403**. | Create IPD registration → 403; discharge (`PATCH`, dummy id) → 403; `GET /api/opd-registrations` → 200 with patient names, fees and vitals. | ❌ | DEF-IPDC-04 |
| TC-IPDC-N02 | Regression | OPD obstetric chip fields | Doctor → an OPD visit with obstetric history → the history chip fields | Values still load, and a new value can still be added. | Not run. | ⚪ |  |
| TC-IPDC-N03 | Regression | IPD & Beds | Receptionist: admit, bed shift, deposit, discharge, cancel | They behave as before this change. | Admit, discharge and cancel behave normally (checked via API). Bed shift and deposit not run. | 🔶 |  |
| TC-IPDC-N04 | Regression | Existing IPD Reports | Clinic Admin → `/reports/ipd`; Nurse token → the same report API | Unchanged and still billing-gated for the admin. The Nurse has no menu entry and the API returns **403**. | As expected. | ✅ |  |
| TC-IPDC-N05 | Regression | Dual-role user | The Doctor + Clinic Admin user enters via "Doctor Panel", then via "Clinic Admin" | Each view shows its own menu, including IPD Patients. The user is **not** redirected like a nurse-only user. | As expected. | ✅ |  |

---

## Defects

Each status column is one round: QA run 1 logged them, fix round 1 is the developer pass. Fix round 2 (03-Dec) is the developer pass on the security run's findings below. Add a column for each retest; don't overwrite an earlier one.

| Defect ID | TC ID | Severity | Summary | QA run 1 (28-Nov) | Fix round 1 (28-Nov) | Fix round 2 (03-Dec) | QA run 2 (04-Dec) | Fix round 3 (04-Dec) | QA run 3 (04-Dec) |
|---|---|---|---|---|---|---|---|---|---|
| DEF-IPDC-01 | C11 | High | Medicine search returns 500 after about 31 s; drug chart shows no suggestions and no error | Open | ✅ Fixed, retest | — (no change) | ✅ Closed: medicine search returns results (C11, C12) | — (no change) | ✅ Closed in run 2 (no change) |
| DEF-IPDC-02 | K15 | Medium | Deleted babies count toward the 9-baby limit, so an admission can be blocked with no babies | Open | ✅ Fixed, retest | — (no change) | ✅ Closed: deleted babies no longer count (K15, D01, D02, D12) | — (no change) | ✅ Closed in run 2 (no change) |
| DEF-IPDC-03 | A02 | Medium | Doctor-only user gets the reception menu (pre-existing) | Open | ✅ Fixed, retest | — (no change) | ✅ Closed: doctor-only user (clinic1_doctor1) gets the doctor menu, no reception items; OPD Queue, Prescriptions, IPD, Patients and EDD Overdue still present (A02, N05) | — (no change) | ✅ Closed in run 2 (no change) |
| DEF-IPDC-04 | N01 | Medium | Nurse can read OPD queue, patients, prescriptions and IPD registrations through the API (pre-existing) | Open | ✅ Fixed, retest | — (no change) | ✅ Closed: nurse gets 403 on all 15 patient-data GETs (opd-registrations, patients, prescriptions, pregnancytenures, ipd bed-history, ipd-deposits, ipd-particulars, opd-particulars) and 200 on `ipd-registrations/{id}` (N01, A01, A08, E11) | — (no change) | ✅ Closed in run 2 (no change) |
| DEF-IPDC-05 | A06, F02 | Medium | Cancelled admissions missing from Admitted between and the Admissions register | Open | ✅ Fixed, retest | — (no change) | ✅ Closed: cancelled admissions listed (A05, A06, F02) | — (no change) | ✅ Closed in run 2 (no change) |
| DEF-IPDC-06 | D16 | Medium | Birth certificate does not print the mode of birth | Open | ✅ Fixed, retest | — (no change) | ✅ Closed: mode of birth printed (D16, D07, D08) | — (no change) | ✅ Closed in run 2 (no change) |
| DEF-IPDC-07 | E01 | Low | Discharge Card opens on Normal for an admission with babies | Open | ✅ Fixed, retest | — (no change) | ✅ Closed: Discharge Card default type correct (E01, E02, E04) | — (no change) | ✅ Closed in run 2 (no change) |
| DEF-IPDC-08 | J14, J17 | Low | Plain HTML tags accepted as void reason and as master-list value | Open | ✅ Fixed, retest | — (no change) | ✅ Closed: HTML tags rejected (J14, J17, G02) | — (no change) | ✅ Closed in run 2 (no change) |
| DEF-IPDC-09 | L01 | Low | Lists return 200 `[]` instead of 404 for another clinic's admission | Open | ✅ Fixed, retest | — (no change) | ✅ Closed: other-clinic lists return 404 (L01, A10, C18) | — (no change) | ✅ Closed in run 2 (no change) |
| DEF-IPDC-10 | — | Medium | Auth login rate limit is one global bucket (5/min for all users); outside this feature | Open | ⏸ Deferred (TenantCore.Auth repo) | ✅ Fixed (Auth + App), retest | 🟡 Verified for one client: 5 wrong logins then 429, window expires and login works. Not run: another machine/user unaffected, forged `X-Client-IP` direct to Auth (needs two machines and direct Auth access). Close after those two are run | ✅ Dev-verified on the running local Auth: two clients get separate limits, and a forged `X-Client-IP` without the key is ignored (see Fix round 3). QA: confirm with two real machines, then close. | 🟡 One client re-checked (429 then login works). Second real machine and forged-header checks not run by QA; dev ran them locally and they pass. Close once QA confirms on two machines |

### Defect details

Causes marked *likely* are inferred and were not proven by debugging. Line numbers are approximate.

#### DEF-IPDC-01: Medicine search fails (High)
- **Steps:** Nurse → admission → Notes & Charts → Drug chart → type `Dolo` or `Para` in the medicine field. Or call `GET /api/medicines/autocomplete?name=Dolo&limit=8`.
- **Actual:** 500 after about 31 s. Correlation ids `84088d94-c245-405d-924a-f68a887b468b`, `2c22e795-64cf-4581-94ca-35114fceaf48`. `GET /api/medicines?page=1&pageSize=2` also fails intermittently (other runs: 1.2 s and 15.8 s).
- **Expected:** suggestions within a few seconds, and a visible message if the search fails.
- **Likely cause:** SQL command timeout on the large global medicine catalogue. See `src/TenantCore.Infrastructure/Repositories/MedicineRepository.cs` (`GetByNamePrefixAsync`, `GetPagedAsync`). Check the error log by correlation id, then the query plan and indexes.
- **Resolution (fix round 1): ✅ fixed. The root cause was confirmed and is in the medicine cache, not the index.** The local database holds 253,322 system medicines (654 MB).
  - **Measured:** reading the whole catalogue takes **18.7 s** on an idle server, before EF builds the objects. The indexed prefix query for "Dolo" takes **0.8 s**, and `IX_Medicines_Name` exists.
  - **How it failed:** searches are served from an in-memory snapshot that a background service (`MedicineCacheWarmupService`) refreshes every 30 minutes, with a 30 s timeout. When that refresh ran past 30 s, the snapshot stayed empty for the whole 30 minutes. While it was empty, *every* search loaded the full catalogue itself (`CachedMedicineRepository.GetSystemMedicinesAsync`), timed out after about 30 s and returned 500. The 1.2 s and 15.8 s timings QA saw are the same code path at different moments.
  - **Fix:**
    1. `CachedMedicineRepository`: while the snapshot is not ready, autocomplete, the paged list and get-by-id now run their own bounded SQL queries (TOP n, index-backed). A request never loads the full catalogue again.
    2. `MedicineCacheWarmupService`: the background read gets a 3-minute timeout, and a failed refresh is retried after 1 minute instead of 30.
    3. `MedicineRepository.GetByNamePrefixAsync`: now untracked and also loads the medicine type, so its result matches the cached one.
    4. `DrugChartPanel.razor`: a failed search now shows "Medicine search is unavailable right now. You can still type the drug name and save." It used to look exactly like "no matches".
  - **Tests:** the cold-cache prefix query is bounded, never fills the cache and never returns another clinic's medicine; cold get-by-id reads live; a failed refresh is retried after the short delay.
  - This was a pre-existing defect in the shared medicine search, so the OPD prescription form benefits too.
- **Retest:** C11 and C12. Also check, straight after an API restart, that `GET /api/medicines/autocomplete?name=Dolo&limit=8` returns in a few seconds. OPD prescription medicine search is a regression check.

#### DEF-IPDC-02: Deleted babies count toward the limit (Medium)
- **Steps:** add 9 babies to an admission → delete all → add one.
- **Actual:** 409 "An admission can have at most 9 baby records." P5 (`IPD-20261128-0005`) is in this state.
- **Cause:** `src/TenantCore.Application/Features/IpdBabies/Handlers/IpdBabyRecordHandlers.cs` (line 30 onward) compares the highest order ever used, deleted rows included, with `MaxBabiesPerAdmission`.
- **Suggested fix:** check the limit against the count of live babies; keep the max order only for numbering.
- **Resolution (fix round 1): ✅ fixed. The cause was as described.**
  - **Limit:** `CreateIpdBabyRecordHandler` now checks the 9-baby limit against **live** babies only.
  - **Numbering:** a new baby takes the **lowest number no live baby holds**. A live baby's number still never changes ("Baby 2" stays Baby 2), but a deleted entry's number is reused.
  - **Why the numbering had to change:** keeping "max + 1" would have broken the database rule `CK_IpdBabyRecords_BabyOrder` (1–9) once orders passed 9. It would also have printed "Baby 3 of 2" on a certificate after a delete.
  - **Unaffected:** certificate numbers belong to the certificate, not the baby number.
  - **Removed:** `IIpdBabyRecordRepository.GetMaxOrderAsync`, which nothing uses any more.
  - **Tests:** all earlier babies deleted → accepted as Baby 1; Babies 1 and 3 live → the new one is Baby 2; 8 live → the new one is 9; 9 live → 409.
- **Retest:**
  - K15 including the clean-up step.
  - P5 (`IPD-20261128-0005`) can now add a baby.
  - D01, D02 and D12 as regression: twin numbering, and delete then re-add.

#### DEF-IPDC-03: Doctor-only user gets the reception menu (Medium, pre-existing)
- **Steps:** log in as Doctor One → enter Clinic One Care.
- **Expected:** doctor menu, no IPD & Beds.
- **Cause:** `src/TenantCore.Web.Client/Pages/Doctor/ClinicLanding.razor`, `EnterClinic` (line 424) sets the active panel to `Other` for any non-admin; `Layout/NavMenu.razor` shows the doctor menu only when the panel is `Doctor`. `Services/ClinicAuthorizationHandler.cs` also sends `X-View-Scope` only for `Doctor`.
- **Resolution (fix round 1): ✅ fixed. The cause was as described.**
  - **Change:** `EnterClinic` now opens the `Doctor` panel for a user who holds Doctor and no admin or reception role. That is the same panel a dual-role user reaches through "🩺 Doctor Panel", including `X-View-Scope: Doctor`, so finance screens show only the doctor's own data.
  - **Unchanged:** users who also hold a reception role (Receptionist, Clinic Manager) still get the reception menu. Admins still go to the admin dashboard.
  - **Stale comment updated:** the comment in `FinanceDashboard.razor`.
  - **Tests:** there are no automated tests here, because the repo has no Blazor page tests.
- **Retest:**
  - A02 with Doctor One: doctor menu with IPD Patients and IPD Registers, and no IPD & Beds.
  - N05, plus a Doctor + Receptionist user if one exists: still the reception menu.

#### DEF-IPDC-04: Nurse can read reception and clinical data (Medium, pre-existing)
- **Steps:** with a Nurse token call `GET /api/opd-registrations`.
- **Actual:** 200 with patient names, fees and vitals. GETs on patients, prescriptions, ipd-registrations and `pregnancytenures/overdue` also return 200. Create and discharge are correctly 403; non-members get 403.
- **Cause:** the GETs in `OpdRegistrationsController`, `PatientsController` and `IpdRegistrationsController` only require `RequireAuthenticated`. Check the prescription and pregnancy controllers too.
- **Note:** decide which reads the Nurse role really needs before restricting them.
- **Resolution (fix round 1): ✅ fixed. The cause was as described.**
  - **What the Nurse screens need:** every call a nurse makes was traced. Outside the IPD clinical endpoints, a nurse needs only three reads: one admission by id (the clinical page header), the clinic's details (letterhead) and the prescription print settings (print margins). The last two contain no patient data and are unchanged.
  - **Now `RequireClinicStaff` (Receptionist, Doctor and the admin roles; not Nurse):** every patient-data read below.

    | Controller | Reads |
    |---|---|
    | `opd-registrations` | list, by id, `doctor-count` |
    | `patients` | list, by id |
    | `prescriptions` | list, by id, `opd/{id}` |
    | `pregnancytenures` | `overdue`, `active/{patientId}`, `patient/{patientId}` |
    | `ipd-registrations` | list, `{id}/bed-history` |
    | `ipd-deposits/{id}`, `ipd-particulars/{id}`, `opd-particulars/by-opd/{id}` | the one read each |

  - **`GET ipd-registrations/{id}`:** now `RequireIpdCareTeam`, so nurses can still open the clinical page, but not the reception list.
  - **Writes:** unchanged.
  - **Unused roles:** Pharmacist and Lab Technician exist only as constants, with no screens and no users, and are excluded by the same policy.
  - **Tests:** `PatientDataReadPolicyTests` pins every read above, plus the care-team read.
- **Retest:**
  - **Nurse is now blocked:** N01, plus a Nurse token on each read above → **403**.
  - **Nurse still works:** A01, A08 (clinical page header loads), E11 and the print pages.
  - **Regression, other roles still read:** Doctor and Receptionist on OPD queue, Patients, Prescriptions, IPD & Beds and EDD Overdue; N03 and N04.

#### DEF-IPDC-05: Cancelled admissions missing (Medium)
- **Steps:** cancel an admission → IPD Patients → Admitted between (range covering it) → Apply.
- **Actual:** the cancelled admission is not listed, here or in IPD Registers → Admissions.
- **Cause:** `src/TenantCore.Infrastructure/Repositories/IpdRegistrationRepository.cs`, `GetRegisterAsync` (line 103) filters out `Cancelled` for both modes.
- **Suggested fix:** exclude cancelled only for Currently admitted. Confirm whether the register should include them.
- **Resolution (fix round 1): ✅ fixed. The cause was as described.**
  - **Change:** `GetRegisterAsync` no longer filters out `Cancelled`. A date range lists every admission in it. "Currently admitted" still lists `Admitted` only.
  - **Decision taken:** both views share one endpoint, so the IPD Registers → Admissions tab lists cancelled admissions too. The register is a record of what happened, and each row shows its status.
  - **UI:**
    - IPD Registers gets a **Cancelled** summary card, so Discharged + Still admitted + Cancelled = Admissions.
    - IPD Patients shows a red "Cancelled" badge.
  - **Tests:** a new Infrastructure test checks that a date range includes cancelled and discharged admissions but not other clinics', and that currently-admitted lists only Admitted.
  - **Product owner to confirm:** that the Admissions register should list cancelled admissions (see Findings in Fix round 1).
- **Retest:** A06 (P3 listed, with a Cancelled badge), F02 (P3 listed, with a Cancelled card), A05 (P3 not listed).

#### DEF-IPDC-06: Mode of birth not printed on the certificate (Medium)
- **Actual:** `src/TenantCore.Web.Client/Pages/Ipd/IpdBirthCertificatePrint.razor` does not render it, although the data returned includes `modeOfBirth`.
- **Decision needed:** TC-IPDC-D16 expects it, but `plan/ipd-clinical-flow/PLAN.md` (about line 512) does not list it. Fix the page or the test case.
- **Resolution (fix round 1): ✅ fixed by changing the page.** The certificate now prints a line "Mode of delivery: Normal / Vacuum / Forceps / LSCS / LSCS with tubal ligation", after the weight.
  - **Why fix the page:** the data was already in the API response, and the delivery register and discharge card already show it.
  - **No API change.**
  - **Still births** get no certificate, so "Still birth" never prints.
- **Retest:** D16, D07 and D08 (print page).

#### DEF-IPDC-07: Discharge Card default type (Low)
- **Cause:** `src/TenantCore.Web.Client/Pages/Ipd/Clinical/DischargeCardTab.razor` (line 48) starts with `_type = DischargeCardType.Normal` and always sends it, so the API default (Delivery when babies exist) is never used.
- **Suggested fix:** send no `type` on first load and select the tab from the response.
- **Resolution (fix round 1): ✅ fixed as suggested.**
  - **First load:** sends no `type`, so the server's default applies (Delivery when the admission has babies). The selected tab and the cache follow the response.
  - **Choosing a type:** once the user picks one, it is kept.
  - **After a change:** a record or baby change re-asks the server for its default, unless the user picked a type.
  - **Unchanged:** each type is still fetched at most once per record version (E02).
- **Retest:** E01 (P1 opens on Delivery, P2 on Normal), E02, E04.

#### DEF-IPDC-08: HTML tags accepted (Low)
- **Steps:** `POST …/babies/{babyId}/certificate/void` with `{"reason":"<b>x</b>"}` → 204. `POST /api/obstetric/history-lookup` with value `<b>x</b>` → 200.
- **Cause:** these validators use `HasNoScriptInjection` (`src/TenantCore.Application/Common/HtmlSanitizationRules.cs`), which blocks scripts and event handlers only. `HasNoHtmlTags` exists there but is not used. No script execution was demonstrated.
- **Resolution (fix round 1): ✅ fixed. The cause was as described.**
  - **New rule:** `HtmlSanitizationRules.HasNoHtmlTagMarkup` refuses tag-shaped text (`<b>`, `</p>`, `<img …>`, `<!-- -->`) and is now on the void reason and the master-list value. Both give the existing message "… must not contain script or HTML markup."
  - **Why not `HasNoHtmlTags`:** it refuses any `<` or `>`, which would also block clinical values such as "SpO2 < 90" or "Hb <7 g/dL". The new rule allows those bare comparisons.
  - **Tests:** `<b>x</b>`, `<i>Hb</i>`, `</p>` and `<!-- -->` are refused; "SpO2 < 90", "Temp > 100 F" and "Hb <7 g/dL" are accepted.
- **Retest:** J14(c) and J17. Also check that G02 still adds normal values.

#### DEF-IPDC-09: 200 instead of 404 on lists (Low)
- **Steps:** header = another clinic, `{reg}` = a Clinic One admission → GET any notes list, babies or documents.
- **Actual:** 200 `[]` (same for an unknown id). No data leaks.
- **Likely cause:** the list handlers filter by clinic but do not first check that the admission exists in that clinic.
- **Resolution (fix round 1): ✅ fixed. The likely cause was confirmed.**
  - **New check:** `IIpdAdmissionReadGuard`, the read-side counterpart of the write guard. It returns 401 when the caller has no access to the clinic, and 404 when the admission does not exist in that clinic. It uses a cheap existence query, `IIpdRegistrationRepository.ExistsForClinicAsync`.
  - **Where it runs:** first in all 10 list reads: the 8 notes and charts lists (through the shared list base), the lab sets, babies and documents.
  - **Tests:** another clinic's admission returns 404 and reads no rows, for notes and for babies. The list tests now run through the real check.
- **Retest:** L01 (every call is 404, including the 8 notes lists, babies and documents), plus any list with an unknown `{reg}` → 404. A08, A10 and C18 as regression: lists still load for a real admission.

#### DEF-IPDC-10: Global login rate limit (Medium, outside this feature)
- **Actual:** logins are limited to 5 a minute; further calls get 429 with an empty body.
- **Cause:** `TenantCore.Auth/src/TenantCore.Auth.API/Program.cs` (about lines 158–180): the `customer-signin` and `admin-signin` fixed-window limiters have no partition key, so each is shared by all users, although the comment says per client IP.
- **Suggested fix:** partition by client IP (and consider the account).
- **Re-checked 2-Dec-2026:** still open in source and still seen in the browser. See [the security QA section](#auth-and-user-management-security-qa--separate-run-1921-nov-2026-cross-reference).
- **Fix round 1: ⏸ deferred, not changed.**
  - **Why:** the code is in the **TenantCore.Auth** repo, and the workspace rule is one repo per task unless a cross-repo change is explicitly requested.
  - **Not a regression:** this feature does not cause it.
  - **Next step:** raise it as its own Auth task. Partition both sign-in limiters by client IP (or IP plus account).
- **Resolution (fix round 2, 03-Dec-2026): ✅ fixed.** The repo owner asked for the security run's findings to be fixed, so this round covers TenantCore.Auth too. The root cause was confirmed and has **two parts**:
  1. **Auth:** `admin-signin` and `customer-signin` had no partition key, so there was one 5-a-minute bucket for every caller.
  2. **App:** TenantCore.App proxies every customer login (`api/auth/login` → Auth), so Auth sees *the App server* as the caller. Partitioning by Auth's own remote address would still have put every user in one bucket.
  - **Fix:**
    - **Auth:** both limiters are now partitioned per client (`RateLimiting/SignInRateLimitPartition.cs`).
    - **App:** the login proxy (`AuthController`) passes the browser's address in `X-Client-IP` on login and 2FA-validate.
    - **Trust:** Auth uses `X-Client-IP` **only** when the request also carries the shared internal key (`X-Internal-Service-Key`, the same secret App already uses for Auth's internal endpoints). A direct caller without the key is bucketed by its own address, so it can't dodge the limit with a fake header. A browser-sent `X-Client-IP` is never relayed by App.
  - **Config:** App's `AuthInternalApi:ServiceKey` must equal Auth's `InternalApi:ServiceKey`; both are already set locally. If App has no key, nothing is forwarded and logins through App share one bucket again, so check the key in every environment.
  - **Unchanged:** still 5 per minute per client, still 429, and the per-account lockout (5 wrong → 15 min) still applies on top.
  - **Tests:** Auth `SignInRateLimitPartitionTests` (8); App `AuthControllerClientIpTests` (4).
- **Retest:** see *Fix round 2 → Retest plan*, rows 1–2. A second machine (or a second network) is needed to prove that one client's bad logins no longer lock out another.

## Observations

| Obs ID | TC ID | Note | Fix round 1 (28-Nov) | QA run 2 (04-Dec) | Fix round 3 (04-Dec) | QA run 3 (04-Dec) |
|---|---|---|---|---|---|---|
| OBS-IPDC-01 | Several | GET responses return timestamps without `Z`; POST responses include it. The UI showed correct IST times. | ➖ Not changed. App-wide behaviour of EF reads, not specific to this feature, and the UI converts correctly. Logged as finding FND-IPDC-04. | — | — | ➖ |
| OBS-IPDC-02 | C14, E05 | Lab unit is duplicated (2.1 lakh lakh/cumm) in the UI table, discharge card and pack when the typed value includes lakh. Worth fixing. | ✅ Fixed: new `LabValueText.Format` is used by the Investigations panel and `InvestigationTable` (card and pack). Retest C14, E05, E08. | ⏳ Not run | — No change needed (covered by 12 unit tests); still needs the QA retest (C14, E05, E08). | ✅ Closed: Investigations panel shows "Hb 11.2 g/dL" and "Platelets 2.1 lakh" (no repeated unit); the discharge card table shows the same (C14, E05). Pack (E08) not printed, but it uses the same table component |
| OBS-IPDC-03 | J10, J11 | The clinical record API accepts a 1-character item (A); the UI blocks it. | ✅ Fixed: clinical-record, progress-note and procedure items need at least 2 characters, the master-list minimum: "Each item must be at least 2 characters." Retest J10, J11, J03. | — | — | ✅ |
| OBS-IPDC-04 | H01 | Document download response has no `X-Content-Type-Options: nosniff` header. | ✅ Fixed: the download response now sends `X-Content-Type-Options: nosniff`. Retest H01 and check the response headers in DevTools. | — | — | ✅ |
| OBS-IPDC-05 | A11, C08, F08 | Message wording differs from the test cases (behaviour is correct). | ➖ No code change. The actual wording is accepted; see *Corrections to test cases* in Fix round 1. | — | — | ➖ |
| OBS-IPDC-06 | J16 | `sections=512` gives 400 with a generic message instead of: Choose at least one valid section to print. | ✅ Fixed: `sections` is read as a number, so the validator's message is returned. Retest J16(b, c) and E08. | — | — | ✅ |
| OBS-IPDC-07 | K25 | Test-case error: 258 = Clinical notes + Drug chart. Card + Drug chart = 257. | ✅ Test case corrected (K25 now uses 257). | — | — | ✅ |
| OBS-IPDC-08 | A11 | Low confidence: a script-injected in-app link to an unknown admission id kept showing the previous patient. A typed URL behaves correctly. Not reproduced through normal navigation. | ✅ Fixed: confirmed in code. The clinical page loaded only once, so when Blazor reused it for a new `{id}` it kept the old patient while the tabs already used the new id. It now reloads and resets every tab when the id changes. Retest A11 and the back/forward steps in Fix round 1. | — | — | ✅ |

---

## Fix round 1 — developer notes (28-Nov-2026)

| Item | Detail |
|---|---|
| Fixed by | Claude (AI assistant), at the repo owner's request |
| Input | The defects and observations QA logged in QA run 1 (above) |
| Branch | `feature/ipd-clinical-flow`. Local `main` = `origin/main` = `5cd98d6` (checked before starting). **Not committed**: the repo owner commits. |
| Database | **No new migration and no schema change.** The `BabyOrder` 1–9 check constraint is unchanged. Nothing to apply beyond the 5 migrations in *Before testing*. |
| Logging | No new commands or endpoints, and no change to the action names in Appendix D. The new 403 and 404 responses appear in ApiRequestLogs as failed requests, like any other (M03). |

### Summary

| Outcome | Count | IDs |
|---|---|---|
| ✅ Defects resolved | 9 | DEF-IPDC-01, -02, -03, -04, -05, -06, -07, -08, -09 |
| ⏸ Defects deferred | 1 | DEF-IPDC-10 (TenantCore.Auth repo, outside this feature) |
| ✅ Observations fixed | 5 + 1 | OBS-IPDC-02, -03, -04, -06, -08; and OBS-IPDC-07 by correcting test case K25 |
| ➖ Observations not changed | 2 | OBS-IPDC-01 (see FND-IPDC-04), OBS-IPDC-05 (wording accepted) |
| 🔎 New findings | 6 | FND-IPDC-01 to FND-IPDC-06 (below) |

Every defect's root cause, fix and retest steps are under its own heading in *Defect details* (the "Resolution (fix round 1)" lines). This table is the quick reference. The remaining new tests cover the observations: 5 for OBS-IPDC-03 and 12 for OBS-IPDC-02.

| Defect | Root cause (confirmed) | Fix | New tests |
|---|---|---|---|
| DEF-IPDC-01 | A request with an empty medicine cache loaded all 253k system medicines (18.7 s to read) and timed out. A failed 30 s warmup left the cache empty for 30 minutes. | An empty cache now uses bounded, indexed SQL queries. The warmup gets a 3-min timeout and retries after 1 min. The drug chart shows a message when the search fails. | 4 |
| DEF-IPDC-02 | The limit used the highest number ever used, deleted babies included | Limit = live babies. A new baby takes the lowest free number. | 3 (plus 1 handler test and 1 repository test reworked) |
| DEF-IPDC-03 | Clicking the clinic card set panel "Other" for every non-admin | A doctor with no admin or reception role gets the Doctor panel | — (no Blazor page tests in repo) |
| DEF-IPDC-04 | 16 patient-data GETs needed only a login | `RequireClinicStaff` on those reads; the single-admission read uses `RequireIpdCareTeam` | 18 |
| DEF-IPDC-05 | The register query removed cancelled admissions in both modes | Removed only in "currently admitted". New "Cancelled" card and badge. | 2 |
| DEF-IPDC-06 | The certificate page never rendered `ModeOfBirth` | "Mode of delivery" line added | — (Blazor page) |
| DEF-IPDC-07 | The card tab started on Normal and always sent it | The first load sends no type and follows the server's default | — (Blazor page) |
| DEF-IPDC-08 | `HasNoScriptInjection` lets plain tags through | New `HasNoHtmlTagMarkup` rule on the void reason and master-list value | 9 |
| DEF-IPDC-09 | List handlers did not check that the admission exists in the clinic | New `IIpdAdmissionReadGuard`, called first by all 10 list reads | 2 |

### New findings (raised during the fix; not defects yet)

| Finding | Area | Note | Suggested owner / next step |
|---|---|---|---|
| FND-IPDC-01 | API authorization (pre-existing) | Finance reads still need only a login, so a Nurse token can read them. They hold amounts and staff names, not patient clinical data. This was outside DEF-IPDC-04's patient-data scope and was not changed. The reads: `amount-handovers` (list, pending, by-session, by id), `expense-records` (list, by-session, by id), `counter-sessions` (active, by id) and `doctor-fee-configs`. | Product owner: decide whether nurses may read finance data. If not, apply `RequireClinicStaff` the same way. |
| FND-IPDC-02 | Medicine search with an empty cache | The **medicines master page** search (`GET /api/medicines?search=`) uses a contains-search over 253k rows while the cache is empty. That is bounded but can take a few seconds, and only in the first minute or so after start or after a failed refresh. Autocomplete is a prefix search on the index and stays fast. | Watch it; add a full-text index only if it is reported as slow. |
| FND-IPDC-03 | IPD free text | DEF-IPDC-08 tightened only the two fields QA flagged. Nurse notes, progress-note findings, addenda and similar fields still accept plain tags such as `<b>x</b>`. They are always shown as text (encoded), so nothing runs. | Optional consistency task: apply `HasNoHtmlTagMarkup` to every IPD free-text field. |
| FND-IPDC-04 | Timestamps (OBS-IPDC-01) | GET responses return `DateTimeKind.Unspecified` from EF, so the JSON has no `Z`. This is app-wide, not specific to this feature, and the UI converts correctly. | Separate task: a global UTC value converter, with regression testing across the app. |
| FND-IPDC-05 | Product decisions taken in this round | (a) Cancelled admissions are listed in "Admitted between" and the Admissions register (DEF-IPDC-05). (b) The certificate prints the mode of delivery (DEF-IPDC-06). (c) A deleted baby's number is reused by the next baby; live babies keep theirs (DEF-IPDC-02). | Product owner to confirm (a) to (c). |
| FND-IPDC-06 | Plan documents | `plan/ipd-clinical-flow/PLAN.md` still says the certificate data has no mode of birth (about line 500) and lists `GetMaxOrderAsync` (about line 503). The "order is never reused" note is now "a live baby's number never changes". | Update the plan once FND-IPDC-05 is confirmed. |

### Corrections to test cases

- **K25:** `sections` 258 → **257** (Card + Drug chart). See OBS-IPDC-07. The row is edited in place and notes the change.
- **Accepted wording (OBS-IPDC-05; behaviour unchanged):**
  - A11: "The requested record was not found."
  - C08: "Sister and note are required."
  - F08: "The end date must be on or after the start date."
- **Expected results that change because of the fixes:**

  | TC | New expected result |
  |---|---|
  | J10, J11, J03 | A 1-character item ("A") → **400** "Each item must be at least 2 characters." "Hb" → 200. |
  | J14(c) | `<b>x</b>` → **400** "The reason must not contain script or HTML markup." |
  | J16(c) | `sections=512` → **400** "Choose at least one valid section to print." |
  | J17 | `<b>x</b>` → **400** "Value must not contain script or HTML markup." |
  | L01 | **Every** call is 404, including the 8 notes lists, babies and documents. |
  | N01 | Nurse `GET /api/opd-registrations` → **403**. |
  | A06, F02 | Cancelled admissions are listed. F02 has a "Cancelled" card. |
  | E01 | P1 opens on **Delivery**. |
  | D16 | The certificate shows "Mode of delivery". |

### Retest plan (QA run 2)

Before starting:
1. Stop and restart the API, so the new build runs and the medicine cache warms from scratch.
2. Press Ctrl+F5 in every browser.
3. No database step is needed.

| # | Fixes | Re-run these cases | Extra checks |
|---|---|---|---|
| 1 | DEF-IPDC-01 | C11, C12 | Right after the restart: `GET /api/medicines/autocomplete?name=Dolo&limit=8` returns within a few seconds, never 500. The OPD prescription form's medicine search still works. |
| 2 | DEF-IPDC-02 | K15 (including clean-up), D01, D02, D12 | P5 (`IPD-20261128-0005`) can add a baby again. Delete Baby 2 of a twin, add a baby → it becomes Baby 2. |
| 3 | DEF-IPDC-03 | A02, N05 | A Doctor + Receptionist user (if one exists) still gets the reception menu. |
| 4 | DEF-IPDC-04 | N01, A01, A08, E11 | **Nurse token → 403** on: `opd-registrations` (list, `{id}`, `doctor-count`), `patients` (list, `{id}`), `prescriptions` (list, `{id}`, `opd/{id}`), `pregnancytenures/*` (3), `ipd-registrations` (list, `{id}/bed-history`), `ipd-deposits/{id}`, `ipd-particulars/{id}`, `opd-particulars/by-opd/{id}`. **Nurse token → 200** on `ipd-registrations/{id}`. Doctor and Receptionist still use OPD queue, Patients, Prescriptions, IPD & Beds and EDD Overdue (N03, N04). |
| 5 | DEF-IPDC-05 | A05, A06, F02 | P3 is listed with a red Cancelled badge and counted in the Cancelled card. It is not in "Currently admitted". |
| 6 | DEF-IPDC-06 | D16, D07, D08 | Each certificate shows "Mode of delivery". |
| 7 | DEF-IPDC-07 | E01, E02, E04 | Switching tabs still sends at most one request per type. |
| 8 | DEF-IPDC-08 | J14, J17, G02 | "SpO2 < 90" can still be added as a list value. |
| 9 | DEF-IPDC-09 | L01, A10, C18 | Any list with an unknown `{reg}` → 404. Lists for a real admission still load. |
| 10 | OBS-IPDC-02 | C14, E05, E08 | "2.1 lakh" shows as "2.1 lakh", not "lakh lakh/cumm". "11.2" still shows "11.2 g/dL". |
| 11 | OBS-IPDC-03 | J10, J11, J03 | — |
| 12 | OBS-IPDC-04 | H01 | DevTools → the download response has `X-Content-Type-Options: nosniff`. |
| 13 | OBS-IPDC-06 | J16 | — |
| 14 | OBS-IPDC-07 | K25 (corrected) | — |
| 15 | OBS-IPDC-08 | A11 | On P1's clinical page, run `Blazor.navigateTo('/ipd/{P2 id}/clinical')` in the DevTools console. The header, record and every tab show **P2**. Browser Back returns to P1 with P1's data. |

**Still open from QA run 1 and not affected by this round:** S01, S02 (second update), F07, K18 (Clinic 4 sequence), K27, L07, M01–M03 and N02. Run them in QA run 2 as well.

### Files changed in fix round 1

| Layer | Files |
|---|---|
| Domain | `Interfaces/IIpdBabyRecordRepository.cs` (`GetMaxOrderAsync` removed); `Interfaces/IIpdRegistrationRepository.cs` (`ExistsForClinicAsync` added) |
| Application | **Babies:** `Features/IpdBabies/Handlers/IpdBabyRecordHandlers.cs`, `Features/IpdBabies/Validators/IpdBabyValidators.cs`<br>**Shared rules:** `Common/HtmlSanitizationRules.cs`, `Features/HistoryLookupItems/Validators/AddHistoryLookupItemCommandValidator.cs`<br>**Read guard (new):** `Features/IpdClinicalRecords/Services/IIpdAdmissionReadGuard.cs`, `IpdAdmissionReadGuard.cs`, registered in `DependencyInjection.cs`<br>**Record validator:** `Features/IpdClinicalRecords/Validators/SaveIpdClinicalRecordCommandValidator.cs`<br>**Note handlers:** `Features/IpdNotes/Handlers/IpdEntryHandlerBases.cs`, `IpdClinicalNoteHandlers.cs`, `IpdExtendedNoteHandlers.cs`, `IpdNursingEntryHandlers.cs`<br>**Note validators:** `Features/IpdNotes/Validators/IpdNoteValidationRules.cs`, `IpdCoreNoteValidators.cs`, `IpdExtendedNoteValidators.cs`<br>**Documents:** `Features/IpdDocuments/IpdDocumentHandlers.cs` |
| Infrastructure | **Medicine cache:** `Caching/CachedMedicineRepository.cs`, `Caching/MedicineCacheWarmupService.cs`<br>**Repositories:** `MedicineRepository.cs`, `IpdBabyRecordRepository.cs`, `IpdRegistrationRepository.cs` |
| Api | **DEF-IPDC-04 policies:** `OpdRegistrationsController.cs`, `PatientsController.cs`, `PrescriptionsController.cs`, `PregnancyTenuresController.cs`, `IpdRegistrationsController.cs`, `IpdDepositsController.cs`, `IpdParticularsController.cs`, `OpdParticularsController.cs`<br>**Observations:** `IpdDocumentsController.cs` (nosniff), `IpdClinicalRecordController.cs` (`sections` read as a number) |
| Web.Client | **New helper:** `Helpers/LabValueText.cs`<br>**IPD pages:** `Pages/Ipd/IpdClinical.razor`, `IpdRegister.razor`, `IpdClinicalRegisters.razor`, `IpdBirthCertificatePrint.razor`<br>**IPD tabs and panels:** `Pages/Ipd/Clinical/DischargeCardTab.razor`, `Clinical/Notes/DrugChartPanel.razor`, `Clinical/Notes/LabResultsPanel.razor`<br>**Component:** `Components/Ipd/InvestigationTable.razor`<br>**Outside IPD:** `Pages/Doctor/ClinicLanding.razor`, `Pages/Admin/FinanceDashboard.razor` (comment only) |
| Tests | **New:** `Api.Tests/Controllers/PatientDataReadPolicyTests.cs`, `Infrastructure.Tests/Repositories/IpdRegistrationRegisterTests.cs`, `Web.Client.Tests/Helpers/LabValueTextTests.cs`<br>**Updated, Infrastructure:** `Caching/CachedMedicineRepositoryTests.cs`, `Caching/MedicineCacheWarmupServiceTests.cs`, `Repositories/IpdBabyRecordRepositoryTests.cs`<br>**Updated, Application:** `IpdBabies/IpdBabyHandlerTests.cs`, `IpdBabies/IpdBabyValidatorAndRegisterTests.cs`, `HistoryLookupItems/HistoryLookupItemTests.cs`, `IpdNotes/IpdNoteHandlerTests.cs`, `IpdNotes/IpdExtendedNoteTests.cs`, `IpdNotes/IpdNoteValidatorTests.cs`, `IpdClinicalRecords/Validators/IpdClinicalRecordValidatorTests.cs` |

DEF-IPDC-01, -03 and -04 were pre-existing outside the IPD clinical screens. Their fixes touch shared code: the medicine cache, clinic entry and the patient-data reads. That is why the regression checks in rows 1, 3 and 4 above matter.

### Build and test results (fix round 1)

| Check | Result |
|---|---|
| `dotnet build TenantCore.slnx` | 0 errors. The warnings are all in files this round did not touch. |
| Visual Studio 2022 MSBuild, solution build plus a forced rebuild of `TenantCore.Web.Client` | 0 errors (the only warning is the existing RZ10012 in `App.razor`) |
| `dotnet test TenantCore.slnx` | **2,248 passed, 0 failed** (before this round: 2,193) |

| Suite | Before | After | New |
|---|---|---|---|
| Domain.Tests | 177 | 177 | 0 |
| Application.Tests | 1,468 | 1,487 | 19 |
| Api.Tests | 386 | 404 | 18 |
| Infrastructure.Tests | 141 | 147 | 6 |
| Web.Client.Tests | 21 | 33 | 12 |
| **Total** | **2,193** | **2,248** | **55** |

Not verified by automated tests: the Blazor page changes (DEF-IPDC-03, -05 UI, -06, -07, OBS-IPDC-08) and the medicine timing against real SQL Server. QA run 2 covers them.

---

## Auth and user-management security QA — separate run, 19–21 Nov 2026 (cross-reference)

This run is **not part of the IPD clinical flow**. It tested the security fixes in TenantCore.Auth and TenantCore.App against [`SECURITY-FIX-QA-TEST-PLAN.md`](../../../SECURITY-FIX-QA-TEST-PLAN.md). It is recorded here because it shares the local environment and accounts, and because it touches **DEF-IPDC-10**.

| Item | Detail |
|---|---|
| Tested by | Claude (AI assistant), at the repo owner's request |
| Tested on | 19–21 Nov 2026 (IST), Chrome against `https://localhost:7246` |
| Method | Live UI for the admin, login and role flows. Calls from the browser session with each user's own token for the API cases. The UI was re-run on 20–21 Nov because the first pass was partly API-driven. |
| Skipped | OTP and 2FA cases (deferred by the repo owner); platform-admin login (needs the Admin portal and 2FA) |
| Full results | `QA-TEST-RESULTS-2026-11-19.md` (kept outside the repo) |

**The IPD fixes were not retested in this run.** DEF-IPDC-01 to -09 and the observations still need QA run 2 as listed in *Retest plan* above. Nothing in this section changes their status.

### DEF-IPDC-10 — re-checked: still open, and the earlier description needs one correction

- **Source re-read on 2-Dec-2026:** `TenantCore.Auth/src/TenantCore.Auth.API/Program.cs` still declares `admin-signin` and `customer-signin` with `AddFixedWindowLimiter(...)` and **no partition key**. That is one shared bucket for all callers, even though the comment above it says "per client IP".
- **Seen in the browser:** quick repeated logins got an empty **429** after 5 in a minute. The lockout test had to be spread across separate minutes.
- **Correction:** an earlier note from this run called the limit "per IP". That was taken from the code comment and is wrong. With the limiter as written, one client's bad logins can lock **every** user out of login for the rest of the minute. One client cannot show this on its own, so a second-machine check is still worth doing after the fix.
- **Status:** unchanged, ⏸ deferred (TenantCore.Auth repo). *(As of 2-Dec.)* **Fix round 2 (03-Dec): ✅ fixed** in Auth and App. See DEF-IPDC-10 in *Defect details* and Fix round 2.

### Results

Accounts: A = `clinic1admin` (Clinic One owner), D = `clinic1admin2` (second Clinic Admin), B = `clinic1_recep1` (Receptionist), C = `clinic2admin` (Clinic Two owner, and Receptionist in Clinic One).

| TC ID | Result | Evidence |
|---|---|---|
| AUTH-2FA-01, -02 | ✅ | B enabling, confirming or disabling 2FA for D → "Unauthorized." |
| AUTH-PROFILE-01, -02, -03 | ✅ | B cannot read or edit D's profile; B can read and save their own |
| AUTH-REMOVED-03 | ✅ | App activate and deactivate routes → 404 |
| AUTH-REMOVED-01, -02 | 🔶 | Checked through the App (404). The Auth host could not be called directly from the browser (CORS and certificate) |
| AUTH-LOCKOUT-01, -02, -03 | ✅ | 1 wrong password is not a lockout. 5 wrong → the 6th correct attempt gets the same "Invalid credentials". After 15 minutes the correct password logs in and the counter is reset |
| E2E-02 | ✅ | Login page shows plain "Invalid credentials" while locked |
| AUTH-LASTADMIN-02 | ✅ | With A and D as admins, D's role change works and is reverted |
| AUTH-LASTADMIN-01 | ❌ / 🔶 | See FND-SEC-01. Owner case only. The Clinic Two UI shows no action buttons on the sole owner, so the backend refusal for the non-owner case is **not verified** |
| AUTH-REGRESSION-01 | ✅ | Register, verification email, verify, login |
| AUTH-REGRESSION-02 | ⛔ | See FND-SEC-02 |
| AUTH-REGRESSION-03 | ⚪ | Refresh token not run |
| AUTH-LOCKOUT-04 | ⚪ | Needs the Admin portal and 2FA |
| APP-ASSIGN-01 | ✅ | B: assign, mapping, change role and invite-existing → all 403 |
| APP-ASSIGN-02 | 🔶 | UI only: C in Clinic One (Receptionist) has no admin menu, and `/admin/users` redirects to the dashboard. The API 403 against Clinic One as C was **not run** |
| APP-ASSIGN-03 | ✅ | A invites an existing user, changes D's role in the UI, and deactivates and re-activates a member |
| APP-ROSTER-01 to -04 | ✅ | B gets 403 on users, invitations, deactivated and clinic edit; staff directory stays 200; A gets 200 |
| APP-LISTALL-01 | ✅ | Clinic Admin `GET /api/Application/get-all` → 403 |
| APP-AUDIT-01, -02 | ✅ | A spoofed invited-by value is ignored; the email shows the real caller. The Admin portal audit log was not inspected |
| APP-UI-01 | ✅ | B typing `/admin/users` or `/settings/clinic-profile` goes to the dashboard |
| E2E-01 | ✅ | Steps 1–3 by invite and accept. Step 4: C is Clinic Admin in Clinic Two and Receptionist in Clinic One, each with the matching menu |

### New findings (not yet defects)

| Finding | Area | Note | Suggested next step | Fix round 2 (03-Dec) |
|---|---|---|---|---|
| FND-SEC-01 | Last admin (AUTH-LASTADMIN-01) | As the only admin and clinic owner, A tried to change own role, deactivate own mapping and remove self. All three returned **200 success**, but nothing changed. The plan expects a clear "cannot remove the last administrator" refusal. | Return a clear error, or hide the actions. Re-test with a non-owner sole admin. | ✅ Fixed (Auth + App), retest |
| FND-SEC-02 | Forgot password | The reset email has a date and time but **no reset link**, and no second email followed. A reset could not be completed. May be pre-existing. | Check the forgot-password email template and flow. | ✅ Fixed (Auth + App + Clinic.Notification), retest |
| FND-SEC-03 | Rate limit | See DEF-IPDC-10 above. | Fix in the Auth repo. | ✅ Fixed as DEF-IPDC-10, retest |
| FND-SEC-04 | Add Member, Search Existing | Searching `awez1411+clinic` lists users by **partial email**, including people who are already members of the clinic. | Confirm the search shows only intended users, and hide current members. | ✅ Fixed (Auth + App), retest |
| FND-SEC-05 | My Clinics after approval | After Clinic Two was approved, A (`clinic1admin`) saw **"Linked with 0 clinics"** and no Clinic One card, after two reloads. It showed 1 clinic earlier. Not explained. | Check Clinic One's status and A's membership in the Admin portal. | 🟡 Data checked: no problem found. The page now reports a load failure instead of "0 clinics". Retest |

### Not run, and environment notes

- **Backend checks needing C's token:** refusal when removing, deactivating or changing the role of the last admin on Clinic Two, and the 403 on assign or mapping against Clinic One. The tool blocked reusing the stored session token, so these were not run. Run them in Postman or Swagger as C.
- **Environment:** the local server was very slow at times (the clinics page took about a minute, `dotnet.runtime.js` about 10 s) and browser tabs froze. That was slowness, not an app bug.
- **Data changed and restored:** D's role (Clinic Admin → Receptionist → Clinic Admin), Recep Two deactivated and re-activated. B was locked out for about 15 minutes. New users `clinic1admin2` and `clinic2admin`.

---

## Fix round 2 — security-run findings (03-Dec-2026)

| Item | Detail |
|---|---|
| Fixed by | Claude (AI assistant), at the repo owner's request ("fix the new findings in the test file") |
| Input | The security run above: FND-SEC-01 to -05, and the DEF-IPDC-10 re-check |
| Repos and branches | **TenantCore.Auth:** new branch `fix/qa-security-findings-2026-12`, from `main` fast-forwarded to `origin/main` `3834681` (the earlier security branch is already merged there).<br>**TenantCore.App:** `feature/ipd-clinical-flow`, the same working tree as fix round 1 (`main` = `origin/main` = `5cd98d6`).<br>**Clinic.Notification:** left on `main`. It already holds the owner's own uncommitted work (including `EmailTemplateRenderer.cs` itself), so no branch was created; this round adds one template and one line. |
| Committed? | **No.** The repo owner commits all three. |
| Database | No migration and no schema change in any repo. |
| Deploy together | Forgot password needs **Auth + App + Clinic.Notification**. The rate limit needs **Auth + App**, plus the same internal key in both. The user search needs **Auth + App**. |
| Logging | No new endpoints or events. The reset link and its token are never logged. |

### Summary

| ID | Root cause (confirmed) | Fix | Repos | New tests |
|---|---|---|---|---|
| DEF-IPDC-10 / FND-SEC-03 | Auth's sign-in limiters had no partition key, so every caller shared one bucket. Because App proxies every login, Auth also saw a single caller: the App server. | Auth partitions per client. App forwards the browser's address with the internal key, and Auth trusts it only with that key. Details under DEF-IPDC-10. | Auth, App | 8 + 4 |
| FND-SEC-01 | Auth **did** refuse (`EnsureNotLastAdminAsync`) but answers HTTP 200 with `Success=false`. App's assign, map, remove, delete, status, role-change and re-invite calls checked only the HTTP status, so App replied "… successfully" while nothing changed. Auth's change-role command also replaced the refusal with a generic error, and the refusal text contained the user's internal id. | App checks the response body on **every** Auth mutation, so the refusal comes back as **409** with Auth's message. Auth's message no longer shows the id and is passed through on role change too: "This user is the last active Clinic Admin. Assign another Clinic Admin before removing, deactivating, or changing this user's role." | Auth, App | 2 + 15 (+1 assertion) |
| FND-SEC-02 | Three breaks, all pre-existing, so a reset could never succeed: (1) forgot password sent the **post-reset confirmation** email (date and time, no link) and threw away the link it built; (2) that link pointed at the POST API, not the reset page; (3) the reset page never read a token from the link and sent `userId` in the query string, while Auth reads both from the body. | **Auth:** new `PasswordResetRequest` email with a "Reset my password" button and the link `{FrontendUrl}/auth/reset-password?userId=…&token=…`, valid 24 hours. **App:** the page reads `token` and sends `userId` and `resetToken` in the body; a link without a token shows "This reset link is incomplete…". **Clinic.Notification:** renders the new template (a copy of Auth's; keep the two in sync by hand). The confirmation email still goes out after a successful reset. | Auth, App, Notification | 2 |
| FND-SEC-04 | `user/search` returned up to 10 accounts whose email **contained** a 2-character fragment, with names, emails and **mobile numbers**, to any signed-in user. Current members were included. | Auth matches **one complete email address exactly** (case-insensitive) and leaves out active members of the clinic passed as `applicationId`. A former member (inactive mapping) can still be found to re-add. The mobile number is never returned. App's Add Member box asks for the full address, searches only when it looks complete, and passes the clinic id. | Auth, App | 11 |
| FND-SEC-05 | **Not reproduced; probable cause.** A's data in the local Auth database is intact: active, owner and Clinic Admin of Clinic One, unchanged since 29-Oct. But My Clinics treated a **failed** load of the clinic list (`GetClinicDashboardAsync`) as an empty list and showed "You're linked with 0 clinics". QA noted the server was very slow then (the clinics page took about a minute), so the load most likely failed. | The page now shows "Your clinics could not be loaded. This is a loading problem, not a change to your clinics." with a **Try again** button. | App | — (Blazor page) |

### New findings (fix round 2)

| Finding | Area | Note | Suggested next step |
|---|---|---|---|
| FND-R2-01 | Auth test suite (pre-existing) | **12 Auth tests already fail on clean `main`**, before this round, so this round did not cause them: RoleManagementService 5, PasswordService 2, CurrentUserService 2, UserLoginCommand 2, JwtTokenService 1. This round's result is the same 12 plus 302 passing. | A separate Auth task to fix or update those tests. |
| FND-R2-02 | Temporary-password login (pre-existing, dormant) | A login with `IsTempPassword` sends the user to the reset page **without a token**, and Auth requires one, so that path cannot finish. Nothing sets `IsTempPassword = true` today, so no user can reach it. | Remove the path, or issue a token at login. Decide before temp passwords are used. |
| FND-R2-03 | Rate-limit configuration | The per-client limit through App depends on `AuthInternalApi:ServiceKey` (App) matching `InternalApi:ServiceKey` (Auth). If App's is empty, logins through App share one bucket again, which fails safe but is unfair. | Add both to the deployment checklist for every environment. |
| FND-R2-04 | Last admin, sole **non-owner** admin | Same code path as the owner case, but not retested in this round (it needs C's token, see *Not run* above). | Include in the retest (row 4 below). |

### Retest plan (security fixes)

Before starting:
1. Rebuild and restart **TenantCore.Auth** and **TenantCore.App**. The App API was running in Visual Studio during this round, so stop and restart it there.
2. Deploy or run **Clinic.Notification** with the new template.
3. Press Ctrl+F5 in every browser.

| # | Fix | Steps | Expected |
|---|---|---|---|
| 1 | DEF-IPDC-10 / FND-SEC-03 | Machine 1: 6 quick wrong-password logins for user X. In the same minute, machine 2 (or another network): log in as user Y with the right password. | Machine 1 gets **429** on the 6th. **Y logs in normally**, where before every user was locked out for the minute. |
| 2 | DEF-IPDC-10 (header trust) | Call Auth **directly** (Swagger or Postman, not through App) 6 times in a minute with a different made-up `X-Client-IP` each time and no internal key. | Still **429** on the 6th: the made-up header is ignored. |
| 3 | FND-SEC-01, owner | As A (Clinic One owner and only admin): change own role, deactivate own mapping, remove self. | Each shows the refusal message (API **409**), and **nothing changes**. |
| 4 | FND-SEC-01, non-owner | Make a non-owner the clinic's only Clinic Admin, then try the same three actions on them (also as C against Clinic Two). | Same refusal, nothing changes. |
| 5 | FND-SEC-01, regression | AUTH-LASTADMIN-02 (two admins: role change works), APP-ASSIGN-03 (invite existing, change role, deactivate and re-activate), and re-invite a pending invitation. | All still succeed with their success messages. |
| 6 | FND-SEC-02 | Forgot password for a real account → open the email → **Reset my password** → set a new password → log in with it. | The email has a working button and link. The reset succeeds, login works, and the "Password Reset Confirmation" email follows. |
| 7 | FND-SEC-02, edge cases | (a) Open the same link again. (b) Remove `&token=…` from the link. (c) Forgot password for an unknown email. | (a) "Invalid or expired password reset token." (b) "This reset link is incomplete…" (c) The same "If the email exists…" message, and no email is sent. |
| 8 | FND-SEC-04 | Add Member → Search Existing: type `awez1411+clinic`; then a non-member's **full** email; then a current member's full email; then a former (deactivated) member's. Also `GET /api/auth/user/search?email=awez1411%2Bclinic`. | Partial text → no list (the API returns `[]`). Non-member → exactly that person. Current member → "No account to add with that email…". Former member → found. No response contains `mobileNo` with a value. |
| 9 | FND-SEC-05 | My Clinics normally; then DevTools → Network → block `**/api/Clinic/dashboard` → reload; unblock → **Try again**. | Normal: the clinics are listed. Blocked: "Your clinics could not be loaded" (never "0 clinics"). Try again: the list returns. |

Still not run from the security run: OTP/2FA cases, AUTH-LOCKOUT-04 and AUTH-REGRESSION-03 (refresh token).

### Files changed in fix round 2

| Repo | Files |
|---|---|
| TenantCore.Auth | **Rate limit:** `API/Program.cs`, `API/RateLimiting/SignInRateLimitPartition.cs` (new)<br>**Search:** `API/Controllers/AuthController.cs`, `Application/Commands/Interfaces/ISearchUsersByEmailCommand.cs`, `Application/Commands/Implementations/SearchUsersByEmailCommand.cs`, `Application/Services/Interfaces/IUserService.cs`, `Domain/Interfaces/Repositories/IUserProfileRepository.cs` and `Infrastructure/Data/Repositories/UserProfileRepository.cs` (old fragment search removed)<br>**Forgot password:** `Application/Services/Implementations/UserService.cs` (also search), `Application/Services/Interfaces/Notifications/IEmailTemplateProvider.cs`, `Application/Services/Implementations/Notifications/EmailTemplateProvider.cs`, `Application/Services/Notifications/Templates/PasswordResetRequest.html` (new)<br>**Last admin:** `Application/Services/Implementations/ApplicationService.cs`, `Application/Commands/Implementations/ChangeUserRoleCommand.cs`<br>**Tests:** `SignInRateLimitPartitionTests.cs`, `ChangeUserRoleCommandTests.cs`, `UserServiceForgotPasswordTests.cs`, `UserServiceSearchUsersTests.cs` (all new); `ApplicationServiceLastAdminGuardTests.cs` (one assertion added) |
| TenantCore.App | **Login proxy:** `src/TenantCore.Api/Controllers/AuthController.cs`<br>**Auth client:** `src/TenantCore.Infrastructure/ExternalServices/AuthApplicationService.cs`<br>**Reset password:** `src/TenantCore.Shared/Dtos/Auth/AuthRequestDtos.cs`, `src/TenantCore.Web.Client/Clients/AuthApiClient.cs` (also search), `IAuthApiClient.cs`, `Pages/Auth/ResetPassword.razor`<br>**Add Member:** `Pages/Admin/UserManagement.razor`<br>**My Clinics:** `Pages/Doctor/ClinicLanding.razor`<br>**Tests:** `tests/TenantCore.Api.Tests/Controllers/AuthControllerClientIpTests.cs` and `tests/TenantCore.Infrastructure.Tests/ExternalServices/AuthApplicationServiceBodyCheckTests.cs` (new); `AuthControllerTests.cs` (constructor line only) |
| Clinic.Notification | `Clinic.Notification.Service/Services/EmailTemplateRenderer.cs` (one template id added), `Clinic.Notification.Service/Templates/Auth/PasswordResetRequest.html` (new) |

### Build and test results (fix round 2)

| Repo | Build | Tests |
|---|---|---|
| TenantCore.App | **Web client:** VS 2022 MSBuild forced rebuild, 0 errors, no warnings in changed files.<br>**Api:** the `dotnet` build compiled everything, but the Api project's copy step failed because the App API was running in Visual Studio and locked its `bin` folder. The Api tests were therefore built into a separate folder, with 0 errors. | **2,267 passed, 0 failed:** Domain 177, Application 1,487, Api 408 (+4), Infrastructure 162 (+15), Web.Client 33. |
| TenantCore.Auth | VS 2022 MSBuild and `dotnet`: 0 errors | **302 passed** (+23 new). **12 failed, the same 12 that fail on clean `main`** (FND-R2-01). |
| Clinic.Notification | `dotnet build`: 0 errors. The new template is copied to the output. | No test project in this repo |

Not verified by automated tests: the Blazor page changes (reset page, Add Member box, My Clinics), real e-mail delivery, and the limiter across two machines. The retest plan above covers them.

---

## QA run 2 results (04-Dec-2026)

Tested in Chrome (UI) with the same page's `fetch` for the API, against fix rounds 1 and 2.

### Fix round 2 (security)

| # | Fix | Result |
|---|---|---|
| 1 | DEF-IPDC-10, per-client limit | 🟡 One client: the 6th wrong login in a minute gets 429, and login works again after the window. Second machine not run. |
| 2 | DEF-IPDC-10, forged header | ⏳ Not run (needs direct access to Auth). |
| 3 | FND-SEC-01, owner / sole admin | ✅ Role change, deactivate and remove self refused with 409 and nothing changed (checked on Clinic Two through the API). |
| 4 | FND-SEC-01, non-owner sole admin | ⏳ Not run. |
| 5 | FND-SEC-01, regression | ✅ Two admins: role change works; invite, change role, deactivate and re-activate work; pending invitation re-sent. |
| 6 | FND-SEC-02, reset email | ✅ Email has a working button; reset succeeds, new password logs in, confirmation email arrives. |
| 7 | FND-SEC-02, edge cases | ✅ Reused link, link without token and unknown email behave as expected. |
| 8 | FND-SEC-04, exact-email search | ✅ Partial text returns nothing; non-member found by full email; current member refused; former member found; no mobile number in the response (UI and API). |
| 9 | FND-SEC-05, My Clinics error | ✅ Error with Try again shown (never "0 clinics"); list returns on retry. |

### Fix round 1 (IPD)

DEF-IPDC-01 to -09 pass as in the Defects table. DEF-IPDC-04 was checked as Nurse One (403 on the patient-data endpoints, 200 on the admission detail) and DEF-IPDC-03 as the doctor-only user.

### New observation (for dev)

| Obs ID | Note | Fix round 3 (04-Dec) | QA run 3 (04-Dec) |
|---|---|---|---|
| OBS-IPDC-09 | When the login is rate limited, the login page shows the raw text "Request failed with status TooManyRequests". Suggest a friendly message such as "Too many attempts. Try again in a minute." | ✅ Fixed, retest (see Fix round 3) | ✅ Closed: 6th and 7th wrong logins show "Too many sign-in attempts. Please wait a minute and try again."; attempts 1–5 show "Invalid credentials" |

### Not run

OBS-IPDC-02 (lab unit display), DEF-IPDC-01 failure-message path, DEF-IPDC-08 positive case, the security rows marked above, and the QA run 1 cases still open (S01, S02, F07, K18, K27, L07, M01 to M03, N02). A real other-clinic admission for L01 was not available.

### Test data left behind

Clinic Admin D restored, password `Temp@123`; Recep One active; RT Spoof's invitation re-sent (pending); "Password Reset Confirmation" and "Reset Your Password" emails sent.

---

## Fix round 3 — QA run 2 open items (04-Dec-2026)

| Item | Detail |
|---|---|
| Fixed by | Claude (AI assistant), at the repo owner's request ("fix the ones still open and update the report for QA") |
| Input | QA run 2 above: OBS-IPDC-09 (new), DEF-IPDC-10 (two checks not run), OBS-IPDC-02 (not retested) |
| Repos and branches | **TenantCore.Auth:** `fix/qa-security-findings-2026-12` (same as fix round 2).<br>**TenantCore.App:** `feature/ipd-clinical-flow`.<br>Clinic.Notification is not touched this round. |
| Committed? | **No.** The repo owner commits. |
| Database | No migration and no schema change. |

### What was still open, and what happened to it

| Item | Owner | Fix round 3 |
|---|---|---|
| **OBS-IPDC-09** (rate-limited login shows "Request failed with status TooManyRequests") | Dev | ✅ **Fixed**, details below. |
| **DEF-IPDC-10:** second client unaffected | QA | ✅ **Run by dev** against the running local Auth (IIS, `https://localhost:8081`) and passed. QA to confirm with two real machines. |
| **DEF-IPDC-10:** forged `X-Client-IP` straight to Auth | QA | ✅ **Run by dev** and passed. QA may repeat it, then close DEF-IPDC-10. |
| **OBS-IPDC-02** (lab unit shown twice) | QA | ➖ No code change. The formatter is covered by 12 unit tests; it still needs the QA retest (C14, E05, E08). |
| FND-SEC-01, non-owner sole admin (row 4) | QA | ➖ Same code path as the owner case QA passed; still needs a QA run. |
| QA run 1 cases never run (S01, S02, F07, K18, K27, L07, M01–M03, N02) | QA | ➖ No code involved. |

### OBS-IPDC-09: friendly message when sign-in is rate limited

- **Cause:**
  - Auth's limiter answered **429 with an empty body**.
  - The web client builds its message from the body. With no body, it fell back to `"Request failed with status " + StatusCode`, which printed the enum name `TooManyRequests`.
- **Fix, in both places:**
  - **Auth** (`RateLimiting/SignInRateLimitPartition.cs`, `Program.cs` → `OnRejected`): a 429 now has a JSON body like every other Auth response, `{"success":false,"message":"Too many sign-in attempts. Please wait a minute and try again."}`, plus `Retry-After: 60`. This covers the customer login, 2FA validate and the admin portal login.
  - **App web client** (`Helpers/HttpFailureMessages.cs`, used by `AuthApiClient`): if a failure still arrives with no readable body, it now shows a sentence, never an enum name.
    - 429: "Too many attempts. Please wait a minute and try again."
    - 502, 503 or 504: "The sign-in service is not responding right now. Please try again shortly."
    - Anything else: "Request failed (status N). Please try again."
- **Tests:** Auth `SignInRateLimitPartitionTests.Rejection_Is429_WithAReadableMessage_AndRetryAfter`; App `HttpFailureMessagesTests` (5).

### DEF-IPDC-10: the two checks QA could not run

Run on 04-Dec-2026 against the Auth site already running on local IIS, which has the fix round 2 code QA tested. Every attempt used a made-up address (`ratelimit-probe@example.invalid`) with a wrong password, so no real account was touched or locked. Auth answers a failed login with HTTP 200 and `Success=false`.

| Check | How | Result |
|---|---|---|
| Forged header, no key | 7 calls straight to Auth, each with a different made-up `X-Client-IP` and no internal key | `200 200 200 200 429 429 429`: the header was ignored, and all 7 counted against this machine. The limit hit on the 5th call because one earlier probe in the same minute had already used a slot. ✅ |
| Two clients | With the internal key: client A (one address) 6 times, then client B (another address) once, in the same minute | A: `200 200 200 200 200 429`; **B: `200`**. Client B was not affected by A's lockout. ✅ |
| Key mismatch (side finding) | The same "two clients" check using the key from Auth's `appsettings.json` instead of `appsettings.Development.json` | Every call was counted as this machine (all `429`). The running site uses the Development key, which matches App's Development key, so local login through App works as designed. See FND-R3-01. |

**QA to close DEF-IPDC-10:** repeat the two-client check with two real machines. While machine 1 is locked out (429), machine 2 signs in. Then check the 429 message (OBS-IPDC-09 below).

### New findings (fix round 3)

| Finding | Area | Note | Suggested next step |
|---|---|---|---|
| FND-R3-01 | Config, every deployed environment (confirms FND-R2-03) | **App's base `appsettings.json` has an empty `AuthInternalApi:ServiceKey`**, and Auth's base `appsettings.json` has a different key from its Development file. Only the two Development files match. A deployed App with an empty key forwards no client address, so all logins through it share one 5-a-minute bucket: the original DEF-IPDC-10 symptom. Nothing breaks, but the fix does nothing there. Secrets were not changed in this round. | Set the same key in App (`AuthInternalApi:ServiceKey`) and Auth (`InternalApi:ServiceKey`) in each environment's app settings or Key Vault, before or with this release. |
| FND-R2-01 (still open) | Auth test suite | The 12 Auth tests that already failed on `main` still fail. Most expect role defaults per application type that the code no longer returns (for example "default roles for Clinic" is now empty). Fixing them means deciding the intended behaviour, so they are not part of this round. | A separate Auth task. |

### Retest plan (QA run 3)

Before starting:
1. Rebuild and restart **TenantCore.Auth** and **TenantCore.App**. The running local Auth still has the fix round 2 build, so its 429 body is still empty until it is redeployed.
2. Press Ctrl+F5.

| # | Item | Steps | Expected |
|---|---|---|---|
| 1 | OBS-IPDC-09 | Log in with a wrong password 6 times within a minute | The 6th shows "Too many sign-in attempts. Please wait a minute and try again." Never "Request failed with status TooManyRequests". In DevTools the 429 has a JSON body and `Retry-After: 60`. |
| 2 | DEF-IPDC-10 | Two real machines: machine 1 makes 6 wrong logins; machine 2 logs in correctly in the same minute | Machine 1: 429 with the message from row 1. Machine 2: signs in. Then close DEF-IPDC-10. |
| 3 | OBS-IPDC-02 | C14, E05, E08 | "2.1 lakh" shows as "2.1 lakh"; "11.2" shows as "11.2 g/dL". |
| 4 | FND-SEC-01, non-owner | Fix round 2 retest row 4 | Refused with the last-admin message; nothing changes. |

### Files changed in fix round 3

| Repo | Files |
|---|---|
| TenantCore.Auth | `src/TenantCore.Auth.API/RateLimiting/SignInRateLimitPartition.cs` (rejection body), `src/TenantCore.Auth.API/Program.cs` (`OnRejected`), `src/TenantCore.Auth.Test/Controllers/SignInRateLimitPartitionTests.cs` (+1 test) |
| TenantCore.App | `src/TenantCore.Web.Client/Helpers/HttpFailureMessages.cs` (new), `src/TenantCore.Web.Client/Clients/AuthApiClient.cs`, `tests/TenantCore.Web.Client.Tests/Helpers/HttpFailureMessagesTests.cs` (new) |
| This report | New status line; a "Fix round 3" column in the Defects, Observations and OBS-IPDC-09 tables; this section. QA's run 2 entries are unchanged, except the separator rows of the Defects and Observations tables. QA run 2 added a header cell without a separator cell, so those tables did not render; they now have one cell per column. |

### Build and test results (fix round 3)

| Repo | Build | Tests |
|---|---|---|
| TenantCore.App | `dotnet build TenantCore.slnx` and the VS 2022 MSBuild web client build: 0 errors | **2,272 passed, 0 failed:** Domain 177, Application 1,487, Api 408, Infrastructure 162, Web.Client 38 (+5). |
| TenantCore.Auth | VS 2022 MSBuild and `dotnet`: 0 errors | **303 passed** (+1). The same 12 pre-existing failures (FND-R2-01). |

---

## QA run 3 results (04-Dec-2026)

Chrome, UI and API, against fix round 3.

| # | Item | Result |
|---|---|---|
| 1 | OBS-IPDC-09 | ✅ Wrong password with a made-up email: attempts 1–5 show "Invalid credentials"; the 6th and 7th show "Too many sign-in attempts. Please wait a minute and try again." No raw status text. The 429 response headers (`Retry-After`) were not inspected. After the window, the doctor login worked. |
| 2 | DEF-IPDC-10 | 🟡 Not run on two machines (only one machine was available). Single client behaves as designed. Stays open until run. |
| 3 | OBS-IPDC-02 | ✅ POST `notes/lab` with Hb `11.2`, Platelets `2.1 lakh`, HIV: the API returns `lakh/cumm` as the unit for Platelets, but the Investigations panel shows "Hb 11.2 g/dL" and "Platelets 2.1 lakh", and the Discharge Card tab shows the same. E08 pack not printed. |
| 4 | FND-SEC-01, non-owner | ⏳ Not run (needs a non-owner made sole admin). |

Cleanup: the test lab set was deleted (204); the browser was signed out. Mailbox and invitation side effects from run 2 are unchanged.

---

## Fix round 4 — last two developer items (04-Dec-2026)

| Item | Detail |
|---|---|
| Fixed by | Claude (AI assistant), at the repo owner's request ("only 2 fixes are left, do it") |
| Items | FND-R2-01 (12 Auth tests failing on `main`) and FND-R3-01 (internal service key missing in base config) |
| Repos and branches | **TenantCore.Auth:** `fix/qa-security-findings-2026-12`.<br>**TenantCore.App:** `feature/ipd-clinical-flow`. |
| Committed? | **No.** The repo owner commits. |
| QA retest needed? | **No.** No user-facing behaviour changed. One optional check is listed below. |

### FND-R2-01: the 12 failing Auth tests — ✅ fixed

Every one of the 12 tests described behaviour the code had deliberately moved away from. The code was right and the tests were out of date, so the tests were brought in line. No production behaviour changed, except that one dead method was removed.

| Tests | Why they failed | What changed |
|---|---|---|
| `RoleManagementServiceTests` (5) | They tested `GetDefaultRolesForApplicationType`, a method already marked *deprecated* that always returned an empty list and that nothing called. Roles come from the Roles table (`GetRolesByApplicationTypeAsync`). | **Removed** the dead method from `IRoleManagementService` and `RoleManagementService`. The tests now cover the live code: every customer application type has an admin role (the last-admin guard depends on it); the internal Platform type deliberately has none; roles are mapped from the database with active features only; and the query asks for active roles of the right type only. |
| `CurrentUserServiceTests` (2) | They used an old `application` claim with text values. Tokens carry `app_ids` claims with GUIDs. | They now use `app_ids` with GUIDs, and an unparseable value is skipped. |
| `UserLoginCommandTests` (2) | They expected the exception text ("Database connection failed") on the login page. The login command deliberately shows "An unexpected error occurred." so internals never leak; only a `LoginBlockedException` shows its reason. | They now expect the generic message and check that the exception text is **not** shown. |
| `JwtTokenServiceTests` (1) | It expected the service to start with no `Jwt:SecretKey`. The code deliberately refuses, with no built-in signing key. | Split into two tests: no secret key → refuses to start; only the secret key set → other settings use their defaults. |
| `PasswordServiceTests` (2) | (a) It expected the same password to give the same hash, but BCrypt adds a random salt. (b) It expected a 12-character temporary password; the default is 10. | (a) The hashes differ, and both verify. (b) The default is 10, and a requested length is honoured. |

**Result:** TenantCore.Auth **318 passed, 0 failed** (before: 303 passed, 12 failed).

### FND-R3-01: internal service key — ✅ fixed in code; one config step remains for the owner

- **Code:** both services now check the key at startup and **log an error** when it is missing. The error goes to ApiErrorLogs or AuthErrorLogs, so it shows in the Admin Log Explorer. The key value is never logged. Startup is not stopped, as before.
  - **App** (`Extensions/StartupConfigurationChecks.cs`, called in `Program.cs`): "AuthInternalApi:ServiceKey is not configured. Clinic provisioning cannot call TenantCore.Auth, and the login proxy cannot pass the browser's address, so every login through this API shares ONE sign-in rate-limit bucket …"
  - **Auth** (`RateLimiting/SignInRateLimitPartition.ReportMissingServiceKey`, called in `Program.cs`): "InternalApi:ServiceKey is not configured. … every login through App shares ONE sign-in rate-limit bucket …"
- **Not changed:** no secret was written to any config file.
- **Owner action before release:** in every deployed environment, set App's `AuthInternalApi:ServiceKey` and Auth's `InternalApi:ServiceKey` to the **same** value (app settings or Key Vault). Locally the two Development files already match.
- **Checked 12-Dec-2026 on the local IIS install (`E:\IIS Installed APPs\Tenant.Auth`, `ASPNETCORE_ENVIRONMENT=Development`):** its key matches App's `appsettings.Development.json`. Only fingerprints were compared; no key was printed. **So this environment has no key problem**, which is also why the fix round 3 two-client check passed. The note above applies only where App runs without its Development file and without the key set in app settings or Key Vault: App's base `appsettings.json` has the key empty.
- **Tests:** App `StartupConfigurationChecksTests` (4), Auth `SignInRateLimitPartitionTests` (+3).

### Optional check (QA or owner)

After deploying, open the Admin Log Explorer → errors for App and Auth around the restart time.

| Situation | What to expect |
|---|---|
| The key is set | No "ServiceKey is not configured" row. |
| The key is missing | One such row per service start, which also tells you the per-client login limit is off in that environment. |

### Still open

| Item | Owner | Status |
|---|---|---|
| DEF-IPDC-10, second-client check | QA | ⏳ The only open item. **Testing is on this one machine only** (owner, 12-Dec), so run it as a single-machine check (steps below) instead of with two machines, then close DEF-IPDC-10. |
| FND-SEC-01 non-owner sole admin, and the QA run 1 cases listed under *Not run* | QA | ⏳ Not run; no code involved. |

**DEF-IPDC-10 on one machine.** Two browsers on one machine share one IP address, so the second client is simulated the way App does it: two different `X-Client-IP` values sent with the internal key. Run this from a terminal on this machine against the IIS Auth. Use a made-up email so no real account is locked, and paste the key from App's `appsettings.Development.json` (`AuthInternalApi:ServiceKey`) in place of `<KEY>`:

```bash
U=https://localhost:8081/api/auth/login
B='{"emailId":"ratelimit-probe@example.invalid","password":"wrong"}'
for i in 1 2 3 4 5 6; do curl -sk -o /dev/null -w "%{http_code} " -X POST $U -H "Content-Type: application/json" -H "X-Client-IP: 198.51.100.11" -H "X-Internal-Service-Key: <KEY>" --data "$B"; done; echo
curl -sk -o /dev/null -w "client B: %{http_code}
" -X POST $U -H "Content-Type: application/json" -H "X-Client-IP: 198.51.100.22" -H "X-Internal-Service-Key: <KEY>" --data "$B"
```

| Expected | Meaning |
|---|---|
| Client A: `200 200 200 200 200 429` | Client A is limited after 5 attempts. |
| `client B: 200` | Client B is **not** affected by A's lockout. |

That is the behaviour the two-machine check was meant to prove. A failed login still answers 200 with `success:false`. Dev got exactly this result in fix round 3.

**FND-R3-01 (service key): closed for testing.** Testing is on this machine only, and here the IIS Auth key matches App's Development key (checked 12-Dec). The base-config note matters only for a future deployment elsewhere.

### Files changed in fix round 4

| Repo | Files |
|---|---|
| TenantCore.Auth | **Startup check:** `API/Program.cs`, `API/RateLimiting/SignInRateLimitPartition.cs`<br>**Dead method removed:** `Application/Services/Interfaces/IRoleManagementService.cs`, `Application/Services/Implementations/RoleManagementService.cs`<br>**Tests:** `Test/Services/RoleManagementServiceTests.cs` (rewritten), `CurrentUserServiceTests.cs`, `PasswordServiceTests.cs`, `JwtTokenServiceTests.cs`, `Test/Commands/UserLoginCommandTests.cs`, `Test/Controllers/SignInRateLimitPartitionTests.cs` |
| TenantCore.App | **Startup check:** `src/TenantCore.Api/Extensions/StartupConfigurationChecks.cs` (new), `src/TenantCore.Api/Program.cs`<br>**Tests:** `tests/TenantCore.Api.Tests/Extensions/StartupConfigurationChecksTests.cs` (new) |

### Build and test results (fix round 4)

| Repo | Build | Tests |
|---|---|---|
| TenantCore.App | `dotnet` and VS 2022 MSBuild: 0 errors | **2,276 passed, 0 failed:** Domain 177, Application 1,487, Api 412 (+4), Infrastructure 162, Web.Client 38. |
| TenantCore.Auth | `dotnet` and VS 2022 MSBuild: 0 errors | **318 passed, 0 failed** (before: 303 passed, 12 failed). |

---

## QA run 4 (12-Dec-2026)

Fix round 4 changed no user-facing behaviour (Auth test fixes and a startup log check), so nothing needed a UI retest.

| Item | Result |
|---|---|
| DEF-IPDC-10, single-machine two-client check | ⏳ **Not run by QA.** The curl steps in Fix round 4 need to reach the local IIS Auth at `https://localhost:8081`, and QA's shell cannot reach services bound to this computer's localhost (every call returned `000`, connection failed). A browser call to that origin would need the internal service key typed into the page, so it was not attempted. **Owner or dev: run the two curl blocks from Fix round 4 in a terminal on this machine.** Expected: client A `200 200 200 200 200 429`, client B `200`. If that matches, close DEF-IPDC-10. |
| FND-SEC-01, non-owner sole admin | ⏳ Not run. |

---

## QA run 5 results (16-Dec-2026)

Chrome, UI. Clinic Two Care (`awez1411+clinic2admin@gmail.com`, owner). Doctor One (`clinic1_doctor1`) was used as the second member.

### FND-SEC-01, non-owner sole admin (row 4)

Set-up: Clinic Two's owner has the role **Doctor** only. Add Member → Search Existing → Doctor One as **Clinic Admin** → accepted the invitation from the email → signed in again → Doctor One was then the **only member with the Clinic Admin role** and not the owner.

| Step | Result |
|---|---|
| As Doctor One (sole Clinic Admin, not owner): **Deactivate** himself | ❌ **Not refused.** He was deactivated and moved to the Deactivated tab. |
| Change Role and Remove on himself | ⏳ Not tried (the first action already went through). |
| Is the clinic left with an admin? | Yes, the owner. The clinic card shows the owner as "Doctor · Clinic Admin", so the guard may treat the owner as an admin. |

**For dev (DEV-1):** please confirm which it is. If the owner always counts as an admin, this is by design and the row 4 case can never occur, so close it. If the guard counts only members who hold the Clinic Admin role, a clinic can lose its only such member through Deactivate, which should be refused like the owner case. Expected message: the last-admin refusal (API 409).

### Other findings

| ID | Severity | Finding | Suggested fix |
|---|---|---|---|
| DEV-2 | Low | A user who accepts an invitation and has an old session sees role "User" and "This clinic isn't active yet. Please contact your Clinic Admin to choose a plan", although the clinic is active. Signing in again fixes it. The message is misleading. | Refresh the session after the invitation is accepted, or show "Sign in again to load your new role". |
| ENV-1 | Info | Add Member for an existing user took more than 40 seconds on the local dev server, and several pages needed more than 30 seconds to load. Not a code finding. | None. |
| NOTE | Info | Add Member → Search Existing creates a **pending invitation** that the user accepts from the emailed link; it does not add the person immediately. A deactivated member has only Re-Activate (no Remove) until re-activated. | Confirm both are intended. |

### Cleanup

Doctor One was re-activated and removed from Clinic Two. Clinic Two is back to one member (the owner). The invitation email is in the awez1411 inbox. The browser was signed out.

---

## Fix round 5 — QA run 5 items (16-Dec-2026)

| Item | Result |
|---|---|
| **DEF-IPDC-10** two-client check (QA run 4) | ✅ **Run by dev on this machine against the IIS Auth: passed. Closed.** Client A: `200 200 200 200 200 429`. Client B, same minute: `200`. The 429 has `Retry-After: 60` and "Too many sign-in attempts. Please wait a minute and try again." Made-up email, so no real account was touched. |
| **DEV-1** sole Clinic Admin who is not the owner could be deactivated | ✅ **By design, no code change.** Read from the local Auth database: Clinic Two's owner holds **two** active roles, **Clinic Admin and Doctor** (the card shows "Doctor · Clinic Admin"; the member list shows one role per person, which is why the owner looked like a Doctor only). So an active Clinic Admin remained. The guard does not look at ownership: it refuses whenever no **other** member holds an active Clinic Admin role. Deactivating a member also deactivates their role rows, so a deactivated admin is never counted. |
| **DEV-2** "This clinic isn't active yet" after accepting an invitation | ✅ **Fixed, retest.** The open session still carried the old roles. The "Invitation Accepted!" page now says "Sign in again to load your new role" with a **Sign in again** button that signs out and opens the login page. The locked-clinic page also tells a user who has just accepted an invitation to sign out and in. |
| **ENV-1** slow pages on the local server | ➖ Not a code finding. |
| **NOTE** Search Existing sends a pending invitation; a deactivated member has only Re-Activate | ➖ This is how the screens are built. No change; the product owner may revisit. |

**Retest (DEV-2):** while signed in as the invited user, open the invitation link → **Sign in again** → sign in → the new clinic opens with the new role, with no "isn't active yet" page.

**Deploy:** only **TenantCore.App** changed (web client: `AcceptExistingInvitation.razor`, `ClinicLocked.razor`). Republish App; Auth does not need it. Nothing is committed.

**Build and tests:** web client builds with 0 errors in `dotnet` and VS 2022 MSBuild; its 38 tests pass. No server code changed.

**Still open:** only the DEV-2 retest above, plus the QA run 1 cases listed under *Not run*.

---

## QA run 6 results (16-Dec-2026)

Chrome, UI. Retest of fix round 5.

| Item | Result |
|---|---|
| DEV-2: "This clinic isn't active yet" after accepting an invitation | ✅ **Closed.** Doctor One was signed in (old session), then opened the new invitation link for Clinic Two Care (role Clinic Admin). The page now says "Invitation Accepted!" and "Sign in again to load your new role." with a **Sign in again** button. The button signed him out and opened the login page. After signing in, Clinic Two opened on the Admin Dashboard with the role **Clinic Admin** (menu and dashboard), with no "isn't active yet" page. |
| DEF-IPDC-10, two-client check | ✅ Accepted from dev's fix round 5 run on this machine (client A `200 ×5 then 429`, client B `200`). QA could not reach local Auth from its shell. |
| DEV-1, sole Clinic Admin who is not the owner | ✅ By design (the owner also holds Clinic Admin), as explained in fix round 5. |
| Doctor One removing himself while the owner still holds Clinic Admin | ✅ Allowed, as expected under DEV-1. |

### Not run / skipped

The QA run 1 cases S01, S02, F07, K18, K27, L07, M01 to M03 and N02 (no code involved), the `Retry-After: 60` header on the 429 (dev reports it; QA saw the message only), the discharge pack print (E08, same table component as the card, which passed), and a rate-limit check from two physical machines (testing is on one machine).

### Cleanup

Doctor One was removed from Clinic Two again; Clinic Two has one member (the owner). The latest invitation email is in the awez1411 inbox. The browser was signed out.

---

## Appendix A — enum values for API bodies

| Enum | Values |
|---|---|
| Section (`HistoryItemType`) | 2 Past medical history · 3 Family history · 4 Per abdomen · 5 Per vaginum · 8 Diagnosis · 9 Investigation · 10 Presenting complaint ("History" on the card, "Complaints" on progress notes) · 11 Obstetric history · 12 Clinical examination · 13 Instruction · 14 Mode of delivery · 15 Procedure done · 16 Treated with · 17 Complication · 18 Condition at discharge · 19 Advice on discharge · 21 Baby detail · 22 Drug · 23 Surgeon · 24 Assistant · 25 Anaesthetist · 26 Sister |
| Sections allowed per form | **Clinical record:** 10, 2, 3, 11, 9, 12, 13, 8, 14, 15, 16, 17, 18, 19 · **Progress note:** 4, 5, 21, 10, 13 · **Procedure:** 15, 23, 24, 25 |
| `sex` | 1 Male · 2 Female (3 Other is refused) |
| `modeOfBirth` | 1 Normal · 2 Vacuum · 3 Forceps · 4 LSCS · 5 LSCS with tubal ligation · 6 Still birth |
| `type` (discharge card) | 1 Normal · 2 Delivery |
| `sections` (pack; add the values) | 1 Card · 2 Clinical notes · 4 Investigations · 8 Procedures · 16 PV notes · 32 Nurse notes · 64 Temperature chart · 128 Monitoring chart · 256 Drug chart. Default = 15, All = 511. |
| `testCode` (lab) | 1 Hb · 2 TLC · 3 Platelets · 4 Blood group · 5 Bilirubin · 6 SGOT · 7 SGPT · 8 ALP · 9 Total protein · 10 Albumin · 11 Globulin · 12 A/G ratio · 13 PT · 14 Mean PT · 15 APTT · 16 Control · 17 Urea · 18 Creatinine · 19 BUN · 20 Glucose fasting · 21 Glucose 2 h post meal · 22 Glucose random · 23 Urine routine · 99 Other (needs `testName`) |

## Appendix B — sample request bodies

Use the current UTC time for `recordedAt`, inside the admission (see C05). The LMP must be no more than 10 months ago.

**PUT `/api/ipd-registrations/{reg}/clinical-record`** (`rowVersion` is `null` on the first save; after that, send the value from the last response):
```json
{
  "patientAgeYears": 28,
  "relativeName": "Test Husband",
  "relativeRelation": "Husband",
  "lmp": "2026-03-01",
  "eddByLmp": null,
  "eddByUsg": "2026-12-08",
  "menstrualHistory": "Regular, 28 days",
  "postNatalPeriod": "Uneventful",
  "dischargeType": "Normal discharge",
  "plannedDischargeAt": null,
  "items": [
    { "section": 10, "value": "Labour pains" },
    { "section": 8,  "value": "Primigravida at term in labour" },
    { "section": 9,  "value": "Hb" }
  ],
  "rowVersion": null
}
```

**POST `…/clinical-record/finalize`:** `{ "rowVersion": "<rowVersion from the last GET/PUT>" }`

**POST `…/clinical-record/addenda`:** `{ "text": "Late lab report received: Hb 11.2 g/dL." }`

**POST `…/notes/clinical`** (progress note):
```json
{
  "recordedAt": "2026-11-28T09:30:00Z",
  "seenByDoctorName": "Doctor One",
  "generalCondition": "Fair",
  "temperatureF": 98.6, "pulsePerMin": 88, "bpSystolic": 120, "bpDiastolic": 80, "spo2Percent": 98,
  "cvs": "S1 S2 normal", "rs": "Clear",
  "items": [ { "section": 10, "value": "Mild pain" }, { "section": 13, "value": "Continue IV fluids" } ]
}
```

**POST `…/notes/nursing`:** `{ "recordedAt": "2026-11-28T09:30:00Z", "sisterName": "Sister One", "note": "Patient comfortable, IV running." }`

**POST `…/notes/temperature`:** `{ "recordedAt": "2026-11-28T09:30:00Z", "sisterName": "Sister One", "temperatureF": 99.2 }`

**POST `…/notes/monitoring`:**
```json
{ "recordedAt": "2026-11-28T09:30:00Z", "sisterName": "Sister One", "bpSystolic": 118, "bpDiastolic": 76,
  "pulsePerMin": 84, "bleeding": "Minimal", "urineOutputMl": 300, "spo2Percent": 99, "other": null }
```

**POST `…/notes/pv`:**
```json
{ "recordedAt": "2026-11-28T09:30:00Z", "doneByName": "Doctor One", "cervicalOs": "4 cm", "effacement": "60%",
  "station": "-1", "presentation": "Vertex", "membranes": "Intact", "pelvis": "Adequate",
  "caput": null, "moulding": null, "others": null }
```

**POST `…/notes/medication`** (`medicineId` is the id of a medicine in this clinic's master, or `null` for free text):
```json
{ "recordedAt": "2026-11-28T09:30:00Z", "medicineId": null, "drugName": "Inj. Oxytocin", "dose": "10 IU", "route": "IM", "sisterName": "Sister One" }
```

**POST `…/notes/lab`** (PUT `…/notes/lab/{resultSetId}` with the same shape replaces the set):
```json
{ "recordedAt": "2026-11-28T09:30:00Z",
  "values": [ { "testCode": 1, "testName": null, "value": "11.2" },
              { "testCode": 3, "testName": null, "value": "2.1 lakh" },
              { "testCode": 99, "testName": "HIV", "value": "Non-reactive" } ] }
```

**POST `…/notes/procedure`:**
```json
{ "recordedAt": "2026-11-28T09:30:00Z", "notes": "LSCS under spinal anaesthesia",
  "items": [ { "section": 15, "value": "LSCS" }, { "section": 23, "value": "Doctor One" }, { "section": 25, "value": "Dr Anaes" } ] }
```

**POST `…/babies`** (PUT `…/babies/{babyId}` takes the same body without `closePregnancyTenure`):
```json
{ "sex": 2, "birthDateTime": "2026-11-28T06:15:00Z", "weightGrams": 2850, "modeOfBirth": 1,
  "mctsNumber": "123456789012", "printOnCard": true, "closePregnancyTenure": true }
```

**POST `…/babies/{babyId}/certificate`:** no body. **POST `…/babies/{babyId}/certificate/void`:** `{ "reason": "Wrong weight entered" }`

**POST `/api/obstetric/history-lookup`:** `{ "type": 26, "value": "Sister Two" }` · **PUT `/api/clinic-settings/discharge-pack-defaults`:** `{ "sections": 15 }`

**POST `…/documents`** (multipart form; `--form-string` sends the text fields literally):
```
curl -k -X POST "https://localhost:7246/api/ipd-registrations/{reg}/documents" \
  -H "Authorization: Bearer <token>" -H "X-Application-Id: <clinic id>" \
  -F "file=@usg-report.pdf;type=application/pdf" \
  --form-string "displayName=USG report" --form-string "recordedAt=2026-11-28T09:30:00Z"
```

## Appendix C — database checks (SSMS, read-only)

**The 16 new tables (schema `clinic`):**
- IpdClinicalRecords, IpdClinicalRecordItems, IpdClinicalRecordAddenda
- IpdClinicalNotes, IpdClinicalNoteItems
- IpdNursingNotes, IpdTemperatureEntries, IpdMonitoringEntries
- IpdPvExaminations, IpdMedicationChartEntries, IpdLabResults
- IpdProcedureRecords, IpdProcedureRecordItems
- IpdBabyRecords, IpdDocuments
- ClinicDocumentNumberCounters

**L07 — every row belongs to the same clinic as its parent** (every count must be 0):
```sql
SELECT 'RecordItems' AS T, COUNT(*) AS Mismatches FROM clinic.IpdClinicalRecordItems c JOIN clinic.IpdClinicalRecords p ON p.Id = c.IpdClinicalRecordId WHERE c.ApplicationId <> p.ApplicationId
UNION ALL SELECT 'Addenda',        COUNT(*) FROM clinic.IpdClinicalRecordAddenda c JOIN clinic.IpdClinicalRecords p ON p.Id = c.IpdClinicalRecordId WHERE c.ApplicationId <> p.ApplicationId
UNION ALL SELECT 'NoteItems',      COUNT(*) FROM clinic.IpdClinicalNoteItems c JOIN clinic.IpdClinicalNotes p ON p.Id = c.IpdClinicalNoteId WHERE c.ApplicationId <> p.ApplicationId
UNION ALL SELECT 'ProcedureItems', COUNT(*) FROM clinic.IpdProcedureRecordItems c JOIN clinic.IpdProcedureRecords p ON p.Id = c.IpdProcedureRecordId WHERE c.ApplicationId <> p.ApplicationId
UNION ALL SELECT 'Records',        COUNT(*) FROM clinic.IpdClinicalRecords c JOIN clinic.IpdRegistrations p ON p.Id = c.IpdRegistrationId WHERE c.ApplicationId <> p.ApplicationId
UNION ALL SELECT 'ClinicalNotes',  COUNT(*) FROM clinic.IpdClinicalNotes c JOIN clinic.IpdRegistrations p ON p.Id = c.IpdRegistrationId WHERE c.ApplicationId <> p.ApplicationId
UNION ALL SELECT 'NursingNotes',   COUNT(*) FROM clinic.IpdNursingNotes c JOIN clinic.IpdRegistrations p ON p.Id = c.IpdRegistrationId WHERE c.ApplicationId <> p.ApplicationId
UNION ALL SELECT 'Temperature',    COUNT(*) FROM clinic.IpdTemperatureEntries c JOIN clinic.IpdRegistrations p ON p.Id = c.IpdRegistrationId WHERE c.ApplicationId <> p.ApplicationId
UNION ALL SELECT 'Monitoring',     COUNT(*) FROM clinic.IpdMonitoringEntries c JOIN clinic.IpdRegistrations p ON p.Id = c.IpdRegistrationId WHERE c.ApplicationId <> p.ApplicationId
UNION ALL SELECT 'PvNotes',        COUNT(*) FROM clinic.IpdPvExaminations c JOIN clinic.IpdRegistrations p ON p.Id = c.IpdRegistrationId WHERE c.ApplicationId <> p.ApplicationId
UNION ALL SELECT 'DrugChart',      COUNT(*) FROM clinic.IpdMedicationChartEntries c JOIN clinic.IpdRegistrations p ON p.Id = c.IpdRegistrationId WHERE c.ApplicationId <> p.ApplicationId
UNION ALL SELECT 'LabResults',     COUNT(*) FROM clinic.IpdLabResults c JOIN clinic.IpdRegistrations p ON p.Id = c.IpdRegistrationId WHERE c.ApplicationId <> p.ApplicationId
UNION ALL SELECT 'Procedures',     COUNT(*) FROM clinic.IpdProcedureRecords c JOIN clinic.IpdRegistrations p ON p.Id = c.IpdRegistrationId WHERE c.ApplicationId <> p.ApplicationId
UNION ALL SELECT 'Babies',         COUNT(*) FROM clinic.IpdBabyRecords c JOIN clinic.IpdRegistrations p ON p.Id = c.IpdRegistrationId WHERE c.ApplicationId <> p.ApplicationId
UNION ALL SELECT 'Documents',      COUNT(*) FROM clinic.IpdDocuments c JOIN clinic.IpdRegistrations p ON p.Id = c.IpdRegistrationId WHERE c.ApplicationId <> p.ApplicationId;
```

**C06 / K19 — a deleted entry is kept, not removed:**
`SELECT IsDeleted, DeletedAt, DeletedByUserId FROM clinic.IpdNursingNotes WHERE Id = '<noteId>';` should return `IsDeleted = 1` with a time and a user. Use the matching table for other note types.

**K18 — certificate counter:** `SELECT * FROM clinic.ClinicDocumentNumberCounters;` returns one row per clinic per year. The counter only ever goes up.

## Appendix D — action names in the Log Explorer

- **Clinical record:** IPD Clinical Record Save · IPD Clinical Record Finalize · IPD Clinical Record Addendum
- **Notes and charts** (each has Create, Update and Delete):
  - IPD Progress Note
  - IPD PV Note
  - IPD Nurse Note
  - IPD Temperature Entry
  - IPD Monitoring Entry
  - IPD Drug Chart Entry
  - IPD Lab Results
  - IPD Procedure Record
- **Babies:** IPD Baby Record Create / Update / Delete · Birth Certificate Issue · Birth Certificate Void
- **Documents:** IPD Document Upload · IPD Document Delete
- **Settings:** Master List Item Delete · Discharge Pack Defaults Update

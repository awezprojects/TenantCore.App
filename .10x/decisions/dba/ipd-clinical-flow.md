# DBA — ipd-clinical-flow

## Schema

16 new tables in schema `clinic`, plus one new column on `ClinicFeatureFlags`.

**D12:** every table has a non-null `ApplicationId` that leads an index, child rows included (`IpdClinicalRecordItems`, `IpdClinicalNoteItems`, `IpdProcedureRecordItems`).

| Table | Key indexes / constraints |
|---|---|
| IpdClinicalRecords | unique `IpdRegistrationId`; (ApplicationId, IpdRegistrationId); (ApplicationId, PatientId); FK → IpdRegistrations NoAction; rowversion |
| IpdClinicalRecordItems / Addenda | (ApplicationId, IpdClinicalRecordId); cascade from the record |
| 8 entry tables (notes, charts, drugs, lab, procedures, documents) | (ApplicationId, IpdRegistrationId, RecordedAt); FK → IpdRegistrations NoAction; soft-delete columns |
| IpdLabResults | plus (ApplicationId, IpdRegistrationId, ResultSetId) |
| IpdBabyRecords | (ApplicationId, IpdRegistrationId), (ApplicationId, BirthDateTime), (ApplicationId, MotherPatientId); **unique filtered** (ApplicationId, CertificateNumber) WHERE NOT NULL; CHECK weight 300–6500 and order 1–9 |
| ClinicDocumentNumberCounters | unique (ApplicationId, DocumentType, Year); rowversion |
| ClinicFeatureFlags | + `DischargePackDefaultSections int NOT NULL`. Existing rows get 15 (hand-edited migration default); there is deliberately no model default |

## Migrations (generated, not applied; apply in this order)

1. `20261121072258_AddIpdClinicalRecord`. This includes the **hand-written guarded seed** (`.Seed.cs`): `INSERT … WHERE NOT EXISTS` on (Type, ApplicationId IS NULL, LOWER(Value)). Ids are deterministic (`e91TTTTT-…`), and `Down()` deletes only those ids.
2. `20261121074834_AddIpdCoreNotes`
3. `20261121080345_AddIpdBabyRecordsAndDocumentCounter`
4. `20261121081519_AddIpdExtendedNotes`
5. `20261121082817_AddIpdDocumentsAndPackDefaults`

Every migration only adds tables, indexes and one column. None alters or drops an existing column. Each one's `Up()` also carries the usual `UpdateData` churn on the seeded SubscriptionPlans/AlertSettings timestamps, as every migration in this repo does.

## Risks

- The seed SQL has only been checked by reading, not executed. Run the migrations on a copy of a production database first (R4).
- The filtered unique index and the rowversion conflict paths need SQL Server. Unit tests used EF InMemory, which enforces neither.
- Volume: about 10–60 entry rows per admission per day. All reads are per admission with a covering index, and lists are capped at 2000 rows.

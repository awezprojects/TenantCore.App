# Status — ipd-clinical-flow

| Phase | State |
|---|---|
| 0 Brainstorm / spec | Done (PLAN.md and DECISIONS.md, approved 2026-11-21) |
| 1 Strategy | Done |
| 2 Design | Done (ADR-001; D12 and D13 added during implementation) |
| 3 Planning | Done |
| 4 Implementation | Done: 1a ✅ · 1b ✅ · 2 ✅ · 3a ✅ · 3b ✅ |
| 5 Verification | Automated gates done. **Manual role pass and Log Explorer check pending** (they need a database and a deployment) |
| 6 Delivery | Deploy and rollback plan written. **Not deployed; not committed** |

**Branch:** `feature/ipd-clinical-flow` (TenantCore.App), based on main at `5cd98d6`. Nothing is committed; the user commits.

| Gate | Baseline | Final |
|---|---|---|
| Build | green | green, with no new warnings |
| Tests | 1874 | 2193 (all pass) |
| Files | — | 177 new (29 of them tests), 27 modified |
| Migrations (generated, **not applied**) | — | `20261121072258_AddIpdClinicalRecord` (with the guarded seed in `.Seed.cs`) · `20261121074834_AddIpdCoreNotes` · `20261121080345_AddIpdBabyRecordsAndDocumentCounter` · `20261121081519_AddIpdExtendedNotes` · `20261121082817_AddIpdDocumentsAndPackDefaults` |

**Release blockers:**
1. Apply the migrations, on a copy of production first.
2. Run the manual checklist in `reviews/2026-11-21-qa-report.md`.
3. Get sign-off on security findings S-1 and S-2.
4. Run the full `/feature-security-analysis`.

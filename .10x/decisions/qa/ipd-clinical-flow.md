# QA — ipd-clinical-flow

- **Strategy:** unit tests for every handler, validator, translator and domain rule. EF InMemory tests cover the tracked-graph and tenant-filter behaviour. Api tests cover the role groups.
- **Result:** 2193 tests, all passing; 319 are new. Full report: `.10x/reviews/2026-11-21-qa-report.md`.
- **Open gate:** the migrations are not applied, and the 18-step manual checklist (per role) and the Log Explorer check are still to do.
- **Bugs found during the build and fixed:**
  - `DoctorSignatureBlock` used `TrimStart` on characters, which would have turned "Dr. Rao" into "ao".
  - The baby table would not have shown a newly issued certificate number; the number is now issued before the print window opens.
  - Test-setup issues only, no product bugs: an admission dated "now" made a "+30 min" time be in the future; and a single target-typed `new()` passed to a params parameter was ambiguous.

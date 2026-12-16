# Handoff

**To the user (release owner):** the implementation is complete and its automated tests are green. The remaining steps need a database or an environment:

1. Back up the database, then apply the 5 migrations. See `decisions/devops/ipd-clinical-flow.md`.
2. Run the 18-step manual checklist in `reviews/2026-11-21-qa-report.md`, once per role (Doctor, Nurse, Receptionist, Clinic Admin).
3. Confirm that the action rows appear in the Admin Log Explorer.
4. Sign off security findings S-1 and S-2, and run `/feature-security-analysis ipd-clinical-flow`.
5. Commit on `feature/ipd-clinical-flow`, back-merge `main`, rebuild, then open the PR.

**Runbook:** `decisions/sre/ipd-clinical-flow.md`.

# Security — ipd-clinical-flow

- **Threat model focus:**
  - cross-clinic access, which D12 plus tenant-filtered reads (including child rows) close;
  - cross-admission edits (entry reads filter on both the admission and the clinic);
  - forged author names (D13, resolved on the server);
  - malicious uploads (signature, type and size checks; no SAS URL);
  - certificate-number duplication (counter plus unique index, conflicts return 409);
  - PII in logs (identifiers only).
- **Findings:** none Critical or High.
  - S-1: soft deletes at the writer's policy. Accepted (D6); needs sign-off.
  - S-2: registers show PII to the care team. Accepted (spec §7).
  - Lows and infos are listed in `.10x/reviews/2026-11-21-security-review.md`.
- **Next step:** the full `/feature-security-analysis` workflow before merge.

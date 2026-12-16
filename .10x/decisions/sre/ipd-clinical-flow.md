# SRE — ipd-clinical-flow

## Signals (all through the existing logging, ADR-011)

| Signal | Where | Watch for |
|---|---|---|
| Clinical writes | Log Explorer → App · Actions. The action names start with "IPD …", plus "Birth Certificate Issue/Void" and "Master List Item Delete" | Failed rows; the `ipdRegistrationId` / `noteId` / `babyId` / `documentId` in the context |
| 409 conflicts | ApiRequestLogs (failed requests) | Spikes in "changed by someone else" on the record, or in certificate conflicts |
| Author-name fallback | ApiErrorLogs warnings "Staff directory lookup failed / unreachable" | Means Auth's staff directory is down; notes still save, with author "Clinic staff" |
| Document upload rollback | Warning "IPD document upload rolled back" | Database save failures after a blob upload |
| Unhandled errors | ApiErrorLogs | Anything under `api/ipd-registrations/*/{clinical-record,notes,babies,documents,discharge-*}` or `api/ipd-clinical-reports` |

## Runbook

- **"Notes show 'Clinic staff' as the author":** check Auth's health and `GET api/Application/{id}/staff-directory`. No data repair is needed: the user id is stored.
- **"Certificate number missing or duplicated":** numbers come from `clinic.ClinicDocumentNumberCounters` (per clinic and year). The unique index blocks duplicates, so a duplicate attempt shows up as a 409 and never as a wrong certificate. Never decrement a counter.
- **"Record is locked but needs a correction":** this is by design (D6). Add an addendum. There is no un-finalize.
- **"Document will not download":** the blob is missing → 404. Check the container for `ipd/{applicationId}/{ipdRegistrationId}/{documentId}.*`.

## SLO

No new SLO. These endpoints are human-paced CRUD and fall under the App's existing API SLOs.

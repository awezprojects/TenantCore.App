# DevOps — ipd-clinical-flow

## Deploy

1. Back up `TenantClinicDb`. Test the migrations on a copy of production first (the seed is hand-written SQL).
2. Apply the 5 migrations in order:

   ```
   dotnet ef database update --project src/TenantCore.Infrastructure --startup-project src/TenantCore.Api
   ```

3. Deploy TenantCore.App (API and Blazor client together). The new client calls new endpoints, so the API must not lag behind the client.
4. **No other service changes.** TenantCore.Auth needs none (the Nurse role is already seeded). TenantCore.Admin needs none: the new action rows land in `ActionLogs`, which it already reads, and no `LogEntry` column changed. Clinic.Notification needs none.
5. **No new configuration keys.** Documents use the existing `BlobStorage:ConnectionString` / `ContainerName`.
6. Check the App Service time zone (`WEBSITE_TIME_ZONE`), because the certificate year and the register day boundaries use server local time (R6).

## Rollback

- **App only:** redeploy the previous build. The new tables are simply unused.
- **Schema:** run `dotnet ef database update 20261115144153_AddIpdCancelWindow` to go back to the migration before this feature.
  - This **drops all IPD clinical data** recorded since the deploy.
  - Seed rows are removed by their deterministic ids only.
  - Prefer an app-only rollback.

## Branch

- Work is on `feature/ipd-clinical-flow`, uncommitted; the user commits.
- Before the PR: back-merge `main` and rebuild, per the git workflow memory.

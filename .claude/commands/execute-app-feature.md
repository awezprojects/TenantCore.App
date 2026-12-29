You are implementing a planned feature for **TenantCore.App**. $ARGUMENTS is the feature name (matches the folder under `plan/`).

## Who does each step (subagents)

You (this session) run the workflow and hand each block of work to a subagent. Give every subagent the repo root, this file's path, the step numbers and `$ARGUMENTS`. Subagents don't see this conversation.

| Step | Done by |
|---|---|
| 1–3 load the plan, verify it, print the pre-execution summary | **this session** |
| 4 implement, then 6 multi-tenancy verification | **feature-developer** |
| 5 unit tests | **feature-tester** |
| Test failures caused by production code | Send the tester's report to **feature-developer**, then re-run **feature-tester**. At most 2 rounds; then stop and report. |
| 7 migration reminder | **this session** prints the command the developer returned. Never run it. |
| 8 state snapshot, 9 feature registry | **quick-helper**, given the developer's file table and the new DbSets/registrations |
| 10 summary | **this session**, from the subagents' results |

The steps below are what each subagent follows. If a subagent isn't available in this session, do that step yourself.

---

## Step 1 — Load the plan and context (do NOT re-read the ADRs)

Read only this:

1. `plan/$ARGUMENTS/PLAN.md` — the approved implementation blueprint
2. `.clinerules` (repo root) — self-contained (patterns, rules, validation, testing, tenancy, UI theme, middleware order). Claude Code does **not** auto-load it — read it once now if it is not already in context.

> All paths in this command are relative to the `TenantCore.App/` repo root. If running from the workspace root (via `/execute-feature`), prefix them with `TenantCore.App/`.

`.clinerules` is sufficient for every layer below. Open a single ADR **section** only for an undocumented edge case:

| Layer in plan | Rules already in `.clinerules` | Open an ADR only for |
|--------------|-------------------------------|----------------------|
| Domain | §2 (entities, `IRepository<T>`) | `BaseEntity`/`AuditableEntity` field lists → ADR-002 |
| Application | §2 (CQRS, handlers, validators, translators) | behavior registration → ADR-003 |
| Infrastructure | §2 (EF config, `ClinicRepository<T>`) | repository internals → ADR-004 |
| API | §3 (controllers, authorization, middleware order) | pipeline rationale → ADR-005 |
| Shared | §2 (DTO record shapes) | `Result<T>` / `PagedResult<T>` → ADR-006 |
| Blazor Client | §7 (UI theme essentials) | the full CSS class list → ADR-007 |
| Multi-tenancy | §4 | JWT claim internals → ADR-008 |

> Path note: the ADRs live in `docs/adr/`, **not** `.claude/docs/adr/`.

---

## Step 2 — Verify the plan is complete

Check PLAN.md has all required sections:

- [ ] Overview
- [ ] Entity properties table (if new entity)
- [ ] Files to Create — all layers listed
- [ ] Files to Modify table
- [ ] API Endpoints table
- [ ] Business Rules
- [ ] Implementation Order
- [ ] Multi-Tenancy Checklist (if tenant-scoped)

If any required section is missing or has unfilled placeholders, stop and say:
> "PLAN.md is incomplete — run `/plan-app-feature $ARGUMENTS` first or fill in the missing sections."

---

## Step 3 — Print pre-execution summary

Before writing a single file, print this summary so the user knows what is about to happen:

```
## Executing: <Feature Name>  [TenantCore.App]

Implementation order:
  1. <first step from plan>
  2. <second step>
  ... (all steps)

Files to create: N
Files to modify: N
EF migration required: Yes/No

Starting implementation now.
```

No approval needed — the plan was already approved. Proceed immediately after printing.

---

## Step 4 — Implement in the exact order from PLAN.md

Follow the Implementation Order section from PLAN.md step by step. Do not reorder.

Standard order for TenantCore.App features:
1. Shared DTOs
2. Domain entity
3. Domain repository interface
4. Infrastructure EF configuration
5. Infrastructure repository implementation
6. Modify ClinicDbContext
7. Modify Infrastructure DependencyInjection
8. Application commands + queries
9. Application validators
10. Application translator
11. Application handlers
12. API controller
13. Migration (reminder only — do not run)

### Shared Layer rules (`src/TenantCore.Shared/Dtos/`)

- DTOs are `record` types with `init`-only properties
- Read DTO (`XDto`): all fields the API consumer needs on a detail view
- Summary DTO (`XSummaryDto`): lean version for list views — Id, display name, status only
- Request DTOs (`CreateXRequest`, `UpdateXRequest`): fields the caller provides
- No methods, no validation attributes, no business logic

### Domain Layer rules (`src/TenantCore.Domain/`)

- Entities inherit `AuditableEntity` (when created-by/updated-by matters) or `BaseEntity` (lookup data)
- `Id` is always `Guid`
- Tenant-scoped entities always have `public Guid ApplicationId { get; set; }`
- No EF Data Annotations — configuration goes in Infrastructure
- No static factory methods — entity is a plain POCO
- Repository interface extends `IRepository<T>` and adds only methods the generic interface cannot satisfy

### Infrastructure Layer rules (`src/TenantCore.Infrastructure/`)

- EF configuration: one `IEntityTypeConfiguration<T>` class per entity in `Persistence/Configurations/`
- All constraints defined via Fluent API — `IsRequired()`, `HasMaxLength()`, `HasIndex()`, `IsRowVersion()`
- Relationships configured here, not in entity class
- Repository extends `ClinicRepository<T>` — provides base CRUD automatically
- Custom query methods always filter by `applicationId` for tenant-scoped entities
- Use `AsNoTracking()` on read-only queries
- Never expose `IQueryable<T>` — always materialize (`ToListAsync`, `FirstOrDefaultAsync`)

**Before modifying `ClinicDbContext.cs`:** Read the file, then add `DbSet<T>` in alphabetical order with existing sets.

**Before modifying `DependencyInjection.cs`:** Read the file, then add `services.AddScoped<IXRepo, XRepo>()` following the existing grouping.

### Application Layer rules (`src/TenantCore.Application/Features/<Area>/`)

- Commands and queries: `sealed record` implementing `IRequest<TResponse>`
- Void commands (delete): `sealed record` implementing `IRequest`
- All commands include `Guid ApplicationId` as a property
- Handlers: `sealed class`, primary constructor injection, implements `IRequestHandler<TCommand, TResponse>`
- Handlers throw named domain exceptions on error — no `if/else` returning null
- `SaveChangesAsync()` called once at the end of write handlers — never mid-operation
- Validators: `sealed class` extending `AbstractValidator<TCommand>` — **no manual DI registration needed**
- Translator: `static class` with `static` methods — `ToEntity(command, applicationId)`, `ToDto(entity)`, `ToSummaryDto(entity)`
- Translator never calls `SaveChangesAsync` or any repository

### API Layer rules (`src/TenantCore.Api/Controllers/`)

- Inherit `ClinicControllerBase` — not plain `ControllerBase`
- Constructor injects only `ISender`
- Every action method passes `GetApplicationId()` into the command/query
- Action methods are 3–5 lines: build the command, call `sender.Send()`, return `ActionResult<T>`
- Decorate actions with `[ProducesResponseType]` for each possible response
- Apply `[Authorize(Policy = AuthPolicies.X)]` at class level with the minimum policy; override per-action where a stricter policy is needed

### Logging rules (ADR-011 — mandatory, verify before Step 5)
- Implement the PLAN.md "Logging" section exactly. Every new command's type name ends in `Command`, which makes it action-logged automatically. Add `IActionLogContext` where the plan lists searchable ids.
- External calls use `IHttpClientFactory` (logged by the outbound handler). Webhooks go through a `…Command` with `IActionLogContext`. A background job logs each run that did work via `IActionLogger`.
- Failure paths throw or return ≥ 400. Never return HTTP 200 with an error body, because it would be logged as success.
- Never log bodies, patient or personal data, secrets, tokens, signatures or query strings. `ISkipActionLog` only with the reason written in the plan.

---

## Step 5 — Write Unit Tests

Read `.clinerules` §5 now — the test stack, the `MethodName_Scenario_ExpectedResult` naming rule, and the per-feature coverage matrix are all there. Tests are **not optional** — a feature is not complete without them. (Open `docs/adr/ADR-009-unit-testing.md` only if you want a full test-file template to copy verbatim.)

Create the following test files under `tests/TenantCore.Application.Tests/Features/<Area>/`:

```
Commands/
  Create<Entity>HandlerTests.cs
  Update<Entity>HandlerTests.cs
  Delete<Entity>HandlerTests.cs
Queries/
  Get<Entity>sHandlerTests.cs
  Get<Entity>ByIdHandlerTests.cs
Validators/
  Create<Entity>CommandValidatorTests.cs
  Update<Entity>CommandValidatorTests.cs    (if an Update validator exists)
Translators/
  <Entity>TranslatorTests.cs
```

### Required scenarios per file

**Create handler** — `Handle_ValidCommand_ReturnsNewId`, `Handle_ValidCommand_SetsApplicationIdOnEntity`, `Handle_ValidCommand_MapsAllFieldsToEntity`

**Update handler** — `Handle_ValidCommand_UpdatesEntityFields`, `Handle_EntityNotFound_ThrowsEntityNotFoundException`, `Handle_EntityBelongingToDifferentTenant_ThrowsEntityNotFoundException`

**Delete handler** — `Handle_ValidCommand_DeletesEntityAndSavesChanges`, `Handle_EntityNotFound_ThrowsEntityNotFoundException`

**GetById handler** — `Handle_ExistingEntity_ReturnsMappedDto`, `Handle_NonExistentEntity_ThrowsEntityNotFoundException`

**GetAll handler** — `Handle_EntitiesExist_ReturnsMappedSummaryDtos`, `Handle_NoEntities_ReturnsEmptyList`

**Create validator** — `Validate_ValidCommand_PassesValidation`; one `[Theory]` per required field with `[InlineData("")]` and `[InlineData(null)]`; `Validate_<Field>ExceedsMaxLength_FailsWithError`; `Validate_<Field>AtMaxLength_PassesValidation`; `Validate_EmptyApplicationId_FailsWithError`

**Translator** — `ToEntity_ValidCommand_MapsAllProperties`, `ToEntity_SetsApplicationId`, `ToDto_ValidEntity_MapsAllProperties`, `ToSummaryDto_ValidEntity_MapsDisplayFields`

Run `dotnet test tests/TenantCore.Application.Tests/` to confirm all tests pass before moving on.

---

## Step 6 — Multi-tenancy verification

After all files are written, verify the multi-tenancy checklist from PLAN.md:

- [ ] `ApplicationId` on entity
- [ ] `ApplicationId` in all commands and queries
- [ ] Repository methods filter by `applicationId`
- [ ] Controller uses `GetApplicationId()`, never reads `X-Application-Id` header directly

If any item is unchecked, fix it before proceeding.

---

## Step 7 — Migration reminder

Print the migration command from PLAN.md. **Do not run it automatically.**

```
Migration ready to run:

dotnet ef migrations add <MigrationName> \
  --project src/TenantCore.Infrastructure \
  --startup-project src/TenantCore.Api \
  --output-dir Persistence/ClinicMigrations

Run this when your local database is available.
```

---

## Step 8 — Update state snapshot

Edit `.claude/context/current-state.md` to reflect what was just added:

- Add the new `DbSet<Entity>` row to the DbSets table (alphabetical order, include Tenant-Scoped column)
- Increment "Total DbSets" count by the number of new DbSets added
- Add the new repository registration row to the Repositories table
- Update "Last verified" date to today

Do not rewrite the whole file — edit only the rows that changed.

---

## Step 9 — Update feature registry

Edit `plan/REGISTRY.md`:

- Move the feature from "Planned" to "Executed Features" table (if it was listed under Planned)
- If it was not listed (executed directly without a prior plan entry), add it fresh to "Executed Features"
- Add the new entity/domain to the "Domain Coverage Map" table so future plan sessions know it exists
- Fill in all columns: Feature, Plan Date, Execute Date, New Entities, New DbSets, Files Created, Files Modified

---

## Step 10 — Implementation summary

Print a completion table:

```
## Feature '$ARGUMENTS' implemented  [TenantCore.App]

| File | Action |
|------|--------|
| src/TenantCore.Shared/Dtos/XDto.cs | Created |
| src/TenantCore.Domain/Entities/X.cs | Created |
| ... | ... |
| src/TenantCore.Infrastructure/Persistence/ClinicDbContext.cs | Modified |
| tests/TenantCore.Application.Tests/Features/X/Commands/CreateXHandlerTests.cs | Created |
| tests/TenantCore.Application.Tests/Features/X/Validators/CreateXCommandValidatorTests.cs | Created |
| ... | ... |

Tests: all passing (dotnet test)
State snapshot: updated (.claude/context/current-state.md)
Feature registry: updated (plan/REGISTRY.md)
Migration: pending — run the command above before testing.

Next: run `/feature-security-analysis $ARGUMENTS` before merging.
```

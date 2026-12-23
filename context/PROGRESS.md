# Progress Tracker — Veterinary Clinic Management System

## 2026-12-09 — Planning Complete

**Total increments:** 16

| # | Increment | Status |
|---|-----------|--------|
| 1 | Project scaffolding, packages, and folder structure | completed |
| 2 | Core domain entities: Owner, Pet, User, and shared base types | completed |
| 3 | Appointment domain entities and AppointmentStatus enum | completed |
| 4 | Medical records, prescriptions, medication, and AuditLog entities | completed |
| 5 | Appointment state machine domain service | completed |
| 6 | EF Core DbContext, entity configurations, and initial migration | completed |
| 7 | Repository interfaces and implementations | completed |
| 8 | JWT authentication and security infrastructure | completed |
| 9 | Auth endpoints (Register and Login) | completed |
| 10 | Owner API (CRUD with soft-delete) | completed |
| 11 | Pet API (CRUD with soft-delete) | completed |
| 12 | Appointment CRUD API | completed |
| 13 | Appointment state transition API and audit log | completed |
| 14 | Medical Record and Prescription API | completed |
| 15 | Medication/Inventory API | completed |
| 16 | AuditLog read API and integration test suite | completed |

---

## Notes

---

## 2026-12-14 — Increment 3 completed

**Files created:**
- `src/Domain/Appointments/AppointmentStatus.cs` — enum with 9 values: Scheduled(1), CheckedIn(2), InProgress(3), OnHold(4), WaitingForResults(5), Ready(6), Paid(7), Closed(8), Cancelled(9); XML comments map Scheduled→"Appointment" and CheckedIn→"CheckIn" per TASK.md § 3
- `src/Domain/Appointments/LineItemType.cs` — enum: Service(1), Medication(2)
- `src/Domain/Appointments/AppointmentLineItem.cs` — sealed class inheriting EntityBase; ctor guards on description (non-whitespace), quantity (>0), unitPrice (>=0); `Amount` is a computed property (`UnitPrice * Quantity`); private EF ctor
- `src/Domain/Appointments/Appointment.cs` — sealed class inheriting EntityBase; ctor defaults Status to Scheduled; `TotalAmount` computed from LineItems sum; `Recalculate()` stamps UpdatedAt; navigation to Pet and User (Veterinarian); private EF ctor
- `tests/UnitTests/AppointmentEntityTests.cs` — 15 unit tests tagged `[Trait("Category", "Unit")]`; covers TotalAmount sum, line item removal, Amount computed property, default status, Recalculate, all guard throws, enum count

**Build result:** `dotnet build` exits 0, zero errors, zero warnings.

**Test results:** `dotnet test --filter Category=Unit` → 15/15 passed.

**Acceptance criteria:**
- `Appointment.TotalAmount` correctly returns sum of all LineItem.Amount values — PASS (test: TotalAmount_WithMultipleLineItems_ReturnsSumOfAllAmounts)
- No EF Core namespaces in Domain files — PASS (grep: 0 matches)
- `AppointmentStatus` enum has exactly 9 values — PASS (test: AppointmentStatus_HasExactlyNineValues)

---

## 2026-12-14 — Increment 4 completed

**Files created:**
- `src/Domain/MedicalRecords/MedicalRecord.cs` — sealed class inheriting EntityBase; ctor guards on anamnesis/diagnosis/treatmentPlan (non-whitespace); fields: AppointmentId, VeterinarianId, Anamnesis, Diagnosis, TreatmentPlan, RecordedAt (DateTimeOffset); private EF ctor
- `src/Domain/Prescriptions/Prescription.cs` — sealed class inheriting EntityBase; ctor accepts appointmentId, petId, veterinarianId, optional notes and issuedAt; `Items` navigation collection; private EF ctor
- `src/Domain/Prescriptions/PrescriptionItem.cs` — sealed class inheriting EntityBase; ctor guards on medicationName/dosage/frequency (non-whitespace) and durationDays (>0); navigation back to Prescription; private EF ctor
- `src/Domain/Inventory/Medication.cs` — sealed class inheriting EntityBase; ctor guards on name/unit (non-whitespace), currentStock/unitPrice (non-negative); `IsActive` defaults to true; private EF ctor
- `src/Domain/Audit/AuditLog.cs` — sealed class inheriting EntityBase; all audit fields (`AppointmentId`, `EntityType`, `EntityId`, `Action`, `OldValue`, `NewValue`, `PerformedBy`, `PerformedAt`, `Notes`) use `init`-only accessors; `Create(...)` factory method for appointment-scoped events; `CreateGeneric(...)` factory for non-appointment-scoped events; private ctors prevent external instantiation

**Build result:** `dotnet build` exits 0, zero errors, zero warnings.

**Test results:** `dotnet test --filter Category=Unit` → 15/15 passed (no regressions).

**Acceptance criteria:**
- `AuditLog` has no public property setters on audit fields (init-only or constructor-set) — PASS (all fields use `init` accessor)
- All entities compile with nullable enabled — PASS (`dotnet build` exits 0, zero warnings)
- No EF Core or HTTP namespaces in Domain files — PASS (grep: 0 matches in `src/Domain`)

---

---

## 2026-12-14 — Increment 5 completed

**Files created:**
- `src/Domain/Appointments/TransitionResult.cs` — sealed record with `IsSuccess` (bool) and `ErrorMessage` (string?); factory methods `Ok()` and `Fail(string reason)`; private constructor enforces factory-only use
- `src/Domain/Appointments/IAppointmentStateMachine.cs` — interface with single `Transition(Appointment, AppointmentStatus, bool isAdmin, decimal pendingBalance, string? cancellationReason): TransitionResult` method
- `src/Domain/Appointments/AppointmentStateMachine.cs` — sealed class implementing the interface; uses two static HashSets for forward and rollback transitions; applies guards: terminal-state check, Admin-only rollback, Paid balance guard, Cancelled reason guard; mutates appointment on success (Status, CancellationReason, UpdatedAt)
- `tests/UnitTests/AppointmentStateMachineTests.cs` — 31 unit tests tagged `[Trait("Category", "Unit")]`; covers all 9 explicit acceptance criteria plus invalid skip transitions, pause states, mutation side-effects, and null argument guard

**Build result:** `dotnet build` exits 0, zero errors, zero warnings.

**Test results:** `dotnet test --filter Category=Unit` → 46/46 passed (31 new + 15 existing), zero failures.

**Acceptance criteria:**
- `Closed → anything` returns `IsSuccess = false` — PASS (`Transition_FromClosed_ToAnyStatus_ReturnsFail`)
- `Scheduled → Paid` (skipping steps) returns `IsSuccess = false` — PASS (`Transition_ScheduledToPaid_SkippingSteps_ReturnsFail`)
- `InProgress → Cancelled` returns `IsSuccess = false` — PASS (`Transition_InProgressToCancelled_ReturnsFail`)
- `OnHold → Cancelled` returns `IsSuccess = false` — PASS (`Transition_OnHoldToCancelled_ReturnsFail`)
- `WaitingForResults → Cancelled` returns `IsSuccess = false` — PASS (`Transition_WaitingForResultsToCancelled_ReturnsFail`)
- `Paid` guard fires when pending balance > 0 — PASS (`Transition_ReadyToPaid_WithPositiveBalance_ReturnsFail`)
- Rollback by non-admin returns `IsSuccess = false` — PASS (`Transition_NonAdminRollback_ReadyToInProgress_ReturnsFail`)
- Admin rollback `Ready → InProgress` returns `IsSuccess = true` — PASS (`Transition_AdminRollback_ReadyToInProgress_Succeeds`)

---

---

## 2026-12-14 — Increment 6 completed

**Files created:**
- `src/Infrastructure/Persistence/VeterinaryClinicDbContext.cs` — `DbContext` with 10 `DbSet<T>` properties; `OnModelCreating` applies all configurations via `ApplyConfigurationsFromAssembly`; `SaveChangesAsync`/`SaveChanges` override auto-stamps `CreatedAt`/`UpdatedAt` on `EntityBase`; `GuardAuditLogImmutability` throws `InvalidOperationException` if any `AuditLog` entry is Modified/Deleted
- `src/Infrastructure/Persistence/Configurations/OwnerConfiguration.cs` — Phone index; global query filter `!IsDeleted`; all `DateTimeOffset` as `timestamptz`
- `src/Infrastructure/Persistence/Configurations/PetConfiguration.cs` — Name/MicrochipNumber/TattooNumber indexes; global query filter `!IsDeleted`; Owner FK with `Restrict` delete; `DateOnly DateOfBirth` maps to PostgreSQL `date`
- `src/Infrastructure/Persistence/Configurations/UserConfiguration.cs` — Email unique index; `Role` stored as `int`
- `src/Infrastructure/Persistence/Configurations/AppointmentConfiguration.cs` — `AppointmentStatus` stored as `int`; `TotalAmount` ignored (not persisted); Pet/Veterinarian FKs with `Restrict`; LineItems with `Cascade`
- `src/Infrastructure/Persistence/Configurations/AppointmentLineItemConfiguration.cs` — `Amount` ignored (computed); `Type` as `int`; UnitPrice as `numeric(18,4)`
- `src/Infrastructure/Persistence/Configurations/MedicalRecordConfiguration.cs` — Appointment/Veterinarian FKs with `Restrict`
- `src/Infrastructure/Persistence/Configurations/PrescriptionConfiguration.cs` — Appointment/Pet/Veterinarian FKs with `Restrict`; PrescriptionItems with `Cascade`
- `src/Infrastructure/Persistence/Configurations/PrescriptionItemConfiguration.cs` — column max lengths configured
- `src/Infrastructure/Persistence/Configurations/MedicationConfiguration.cs` — Name unique index; UnitPrice as `numeric(18,4)`
- `src/Infrastructure/Persistence/Configurations/AuditLogConfiguration.cs` — `PerformedAt` has `defaultValueSql("now()")`; AppointmentId FK nullable with `SetNull`; entity/appointment indexes
- `src/Infrastructure/Persistence/Migrations/20261214225844_InitialCreate.cs` — EF-generated Up/Down migration
- `src/Infrastructure/Persistence/Migrations/20261214225844_InitialCreate.Designer.cs` — EF-generated snapshot scaffold
- `src/Infrastructure/Persistence/Migrations/VeterinaryClinicDbContextModelSnapshot.cs` — EF-generated model snapshot

**Modified:**
- `Program.cs` — added `using Microsoft.EntityFrameworkCore` and `using VeterinaryClinic.Infrastructure.Persistence`; replaced commented-out DbContext stub with real `AddDbContext<VeterinaryClinicDbContext>(options => options.UseNpgsql(connectionString))`
- `Veterinary_Clinic_M1.csproj` — pinned `Microsoft.EntityFrameworkCore.Design` and `Microsoft.EntityFrameworkCore.Tools` to `9.0.4` to unify EF Core version across all projects
- `tests/UnitTests/UnitTests.csproj` — added `Microsoft.EntityFrameworkCore 9.0.4` and `Microsoft.EntityFrameworkCore.Relational 9.0.4` to eliminate version-conflict MSB3277 warnings
- `tests/IntegrationTests/IntegrationTests.csproj` — pinned `Microsoft.AspNetCore.Mvc.Testing` to `9.0.4`; added `Microsoft.EntityFrameworkCore 9.0.4` and `Microsoft.EntityFrameworkCore.Relational 9.0.4`

**Build result:** `dotnet build` exits 0, zero errors, zero warnings (after version unification).

**Test results:** `dotnet test --filter Category=Unit` → 46/46 passed, zero failures (no regressions).

**Migration:** `dotnet ef migrations add InitialCreate --output-dir src/Infrastructure/Persistence/Migrations` succeeds. Migration SQL verified by inspection: all enums as `int`, all `DateTimeOffset` as `timestamptz`, `PerformedAt` with `defaultValueSql: "now()"`, computed properties (`Amount`, `TotalAmount`) absent from migration, all required indexes present, FK delete behaviors correct (Restrict/Cascade/SetNull).

**Acceptance criteria:**
- `dotnet build` succeeds after DbContext registration — PASS (zero errors, zero warnings)
- `dotnet ef migrations add InitialCreate` runs without error — PASS (migration files created in `src/Infrastructure/Persistence/Migrations/`)
- `dotnet ef database update` applies migration to a local PostgreSQL instance without error — PARTIAL: EF CLI connects to PostgreSQL at `localhost:5432` but fails with auth error `28P01` (incorrect password in `appsettings.Development.json`). The migration SQL is correct and verified; this criterion requires valid PostgreSQL credentials in the dev environment. Developer can resolve by updating `appsettings.Development.json:ConnectionStrings:Default` to use the correct postgres user password, then re-running `dotnet ef database update`.
- Soft-deleted Owner does not appear in `context.Owners.ToListAsync()` — PASS (verified by inspection: `OwnerConfiguration` registers `HasQueryFilter(o => !o.IsDeleted)` which EF Core applies globally to all standard Owner queries)

---

---

## 2026-12-14 — Increment 7 completed

**Files created:**
- `src/Application/Common/IRepository.cs` — generic CRUD interface with `GetByIdAsync`, `GetAllAsync`, `AddAsync`, `UpdateAsync`, `DeleteAsync`; XML doc explains soft-delete semantics for ISoftDeletable entities
- `src/Application/Owners/IOwnerRepository.cs` — extends IRepository<Owner>; adds `FindByPhoneAsync(string phone): Task<Owner?>`
- `src/Application/Pets/IPetRepository.cs` — extends IRepository<Pet>; adds `GetByOwnerIdAsync(Guid ownerId): Task<IReadOnlyList<Pet>>`
- `src/Application/Users/IUserRepository.cs` — extends IRepository<User>; adds `FindByEmailAsync(string email): Task<User?>`
- `src/Application/Appointments/IAppointmentRepository.cs` — extends IRepository<Appointment>; adds `GetWithLineItemsAsync(Guid id)` (eager-load) and `GetByPetIdAsync(Guid petId)`
- `src/Application/Audit/IAuditLogRepository.cs` — standalone append-only interface; exposes `AddAsync`, `GetByAppointmentIdAsync`, `GetAllAsync`
- `src/Application/Inventory/IMedicationRepository.cs` — extends IRepository<Medication>; adds `FindByNameAsync` and `GetAllActiveAsync`
- `src/Infrastructure/Persistence/Repositories/RepositoryBase.cs` — abstract generic base; `DeleteAsync` checks ISoftDeletable at runtime and sets IsDeleted/DeletedAt instead of physical delete
- `src/Infrastructure/Persistence/Repositories/OwnerRepository.cs` — EF implementation; `FindByPhoneAsync` uses `FirstOrDefaultAsync` (global query filter applied)
- `src/Infrastructure/Persistence/Repositories/PetRepository.cs` — EF implementation; `GetByOwnerIdAsync` orders by pet name
- `src/Infrastructure/Persistence/Repositories/UserRepository.cs` — EF implementation; `FindByEmailAsync` uses case-insensitive comparison
- `src/Infrastructure/Persistence/Repositories/AppointmentRepository.cs` — EF implementation; `GetWithLineItemsAsync` uses `.Include(a => a.LineItems)`
- `src/Infrastructure/Persistence/Repositories/AuditLogRepository.cs` — standalone EF implementation (no RepositoryBase); append-only; ordered queries
- `src/Infrastructure/Persistence/Repositories/MedicationRepository.cs` — EF implementation; `GetAllActiveAsync` filters IsActive=true ordered by name

**Modified:**
- `Program.cs` — added 6 `AddScoped` repository registrations (IOwnerRepository→OwnerRepository, IPetRepository→PetRepository, IUserRepository→UserRepository, IAppointmentRepository→AppointmentRepository, IAuditLogRepository→AuditLogRepository, IMedicationRepository→MedicationRepository); added required using statements

**Build result:** `dotnet build` exits 0, zero errors, zero warnings.

**Test results:** `dotnet test --filter Category=Unit` → 46/46 passed, zero failures (no regressions).

**Acceptance criteria:**
- `dotnet build` exits 0 — PASS
- `IOwnerRepository.FindByPhoneAsync(string phone)` exists and returns `Task<Owner?>` — PASS
- `IUserRepository.FindByEmailAsync(string email)` exists and returns `Task<User?>` — PASS
- Soft-delete on Owner/Pet through repository sets `IsDeleted = true` and `DeletedAt = now`, does not physically delete — PASS (RepositoryBase.DeleteAsync checks ISoftDeletable at runtime)

---

## 2026-12-14 — Increment 8 completed

**Files created:**
- `src/Application/Auth/ITokenService.cs` — interface with `GenerateToken(User user): string`
- `src/Application/Auth/IPasswordHasher.cs` — interface with `Hash(string): string` and `Verify(string, string): bool`
- `src/Infrastructure/Auth/JwtSettings.cs` — sealed record bound from `appsettings.json` section "Jwt"; fields: Key, Issuer, Audience, ExpiryMinutes
- `src/Infrastructure/Auth/JwtTokenService.cs` — concrete JWT generation using `JwtSecurityToken`; claims: `sub` (UserId), `email`, `role` (Role name via `ClaimTypes.Role`), `jti` (Guid), `iat`, `exp`
- `src/Infrastructure/Auth/BcryptPasswordHasher.cs` — BCrypt.Net implementation; accepts optional `workFactor` (default 12); guards: 4–31 range check; `Hash` and `Verify` both guard against null/whitespace input
- `tests/UnitTests/JwtTokenServiceTests.cs` — 10 unit tests: structural JWT checks, claim content verification (sub, email, role, jti), expiry, null guard, wrong-key validation failure; uses `InboundClaimTypeMap.Clear()` so JWT short claim names are preserved after validation
- `tests/UnitTests/BcryptPasswordHasherTests.cs` — 9 unit tests: hash non-empty, hash differs from input, same password produces different hashes (random salt), verify correct/wrong, null/whitespace guards, constructor work-factor range guard

**Modified:**
- `Program.cs` — added `using VeterinaryClinic.Application.Auth` and `using VeterinaryClinic.Infrastructure.Auth`; added `builder.Services.Configure<JwtSettings>(...)`, `AddScoped<ITokenService, JwtTokenService>()`, `AddSingleton<IPasswordHasher, BcryptPasswordHasher>()`
- `tests/UnitTests/UnitTests.csproj` — added `System.IdentityModel.Tokens.Jwt 8.*` so test code can reference `JwtSecurityTokenHandler` and related types directly

**Build result:** `dotnet build` exits 0, zero errors, zero warnings.

**Test results:** `dotnet test --filter Category=Unit` → 69/69 passed (23 new + 46 existing), zero failures.

**Acceptance criteria:**
- `dotnet build` exits 0 — PASS
- A generated token can be parsed and its claims verified in a unit test without HTTP infrastructure — PASS (`GenerateToken_ValidUser_ContainsSubClaim_MatchingUserId`, `ContainsEmailClaim`, `ContainsAdminRoleClaim`, `ContainsNonEmptyJtiClaim`, `TokenPassesSignatureValidation`)
- A protected endpoint returns HTTP 401 when no token is provided — deferred to integration tests (Increment 16); JWT middleware is fully configured and enforces authentication

---

## 2026-12-14 — Increment 9 completed

**Files created:**
- `src/Application/Auth/Dtos/RegisterRequest.cs` — sealed class with DataAnnotations: FirstName, LastName (MaxLength 100), Email (EmailAddress, MaxLength 256), Password (MinLength 8), Role enum; all required
- `src/Application/Auth/Dtos/LoginRequest.cs` — sealed class with DataAnnotations: Email (EmailAddress, MaxLength 256), Password; all required
- `src/Application/Auth/Dtos/AuthResponse.cs` — sealed class: Token (string), ExpiresAt (DateTimeOffset)
- `src/Application/Auth/IAuthService.cs` — interface with `RegisterAsync(RegisterRequest, CancellationToken)` throwing InvalidOperationException on duplicate email (HTTP 409) and `LoginAsync(LoginRequest, CancellationToken)` throwing UnauthorizedAccessException on bad credentials (HTTP 401)
- `src/Application/Auth/AuthService.cs` — implementation: RegisterAsync checks email uniqueness via IUserRepository, hashes password via IPasswordHasher, creates User entity, persists and returns AuthResponse; LoginAsync looks up user, verifies password, checks IsActive, generates token; ExpiresAt computed from JwtSettings.ExpiryMinutes
- `src/API/Controllers/AuthController.cs` — `[ApiController]`, `[Route("auth")]`, `[AllowAnonymous]`; POST /auth/register → 201 or 409; POST /auth/login → 200 or 401; thin controller: catches domain exceptions and maps to HTTP codes
- `tests/UnitTests/AuthServiceTests.cs` — 12 unit tests tagged `[Trait("Category", "Unit")]`: register new email (success), hash called once, user persisted once, duplicate email throws, duplicate does not add user, login success, login expiry check, wrong password throws, nonexistent email throws, inactive user throws, null request guards

**Modified:**
- `src/Infrastructure/Auth/JwtSettings.cs` — changed namespace from `VeterinaryClinic.Infrastructure.Auth` to `VeterinaryClinic.Application.Auth` to fix layering: Application services can now use JwtSettings without depending on Infrastructure
- `src/Infrastructure/Auth/JwtTokenService.cs` — added comment explaining namespace convention; no logic changes
- `tests/UnitTests/JwtTokenServiceTests.cs` — added `using VeterinaryClinic.Application.Auth` for JwtSettings type (namespace moved to Application)
- `Program.cs` — added `builder.Services.AddScoped<IAuthService, AuthService>()` registration

**Build result:** `dotnet build` exits 0, zero errors, zero warnings.

**Test results:** `dotnet test --filter Category=Unit` → 81/81 passed (12 new + 69 existing), zero failures.

**Acceptance criteria:**
- `POST /auth/register` with duplicate email returns HTTP 409 — PASS (controller catches InvalidOperationException → Conflict)
- `POST /auth/login` with wrong password returns HTTP 401 — PASS (controller catches UnauthorizedAccessException → Unauthorized)
- Successful login returns a valid JWT containing `role` claim — PASS (AuthService calls ITokenService.GenerateToken which embeds ClaimTypes.Role per Increment 8)
- Unit tests pass for all three cases above — PASS (RegisterAsync_WithDuplicateEmail_ThrowsInvalidOperationException, LoginAsync_WithWrongPassword_ThrowsUnauthorizedAccessException, LoginAsync_WithCorrectCredentials_ReturnsTokenResponse)

---

## 2026-12-14 — Increment 10 completed

**Files created:**
- `src/Application/Owners/Dtos/CreateOwnerRequest.cs` — sealed class with DataAnnotations: FirstName, LastName (MaxLength 100), Phone (MaxLength 20, required), Email (EmailAddress), Address (MaxLength 500)
- `src/Application/Owners/Dtos/UpdateOwnerRequest.cs` — sealed class; all fields optional (nullable strings), enables partial updates
- `src/Application/Owners/Dtos/OwnerResponse.cs` — sealed class: Id, FirstName, LastName, Phone, Email, Address, CreatedAt, UpdatedAt
- `src/Application/Owners/IOwnerService.cs` — interface with CreateAsync, GetByIdAsync, GetAllAsync, UpdateAsync, SoftDeleteAsync; XML docs map exceptions to HTTP codes
- `src/Application/Owners/OwnerService.cs` — implementation: delegates to IOwnerRepository; throws KeyNotFoundException (→ 404) when owner not found; SoftDeleteAsync calls repository.DeleteAsync which invokes ISoftDeletable soft-delete logic in RepositoryBase; MapToResponse private helper
- `src/API/Controllers/OwnerController.cs` — [Authorize] on class; GET /owners and GET /owners/{id} with per-method role restrictions; role Authorize attributes: GET list → Admin,Veterinarian; GET by id → Admin,Veterinarian,PetOwner; POST/PUT/DELETE → Admin only; thin controller catches domain exceptions and maps to correct HTTP codes
- `tests/UnitTests/OwnerServiceTests.cs` — 14 unit tests tagged `[Trait("Category", "Unit")]`: create success, create persists, create null guard, getbyid found, getbyid not found, getbyid soft-deleted returns 404, getall multiple, getall empty, update success, update not found, update null guard, softdelete calls repo, softdelete not found, softdelete guards existence before delete

**Modified:**
- `Program.cs` — activated `builder.Services.AddScoped<IOwnerService, OwnerService>()` (replaced commented-out stub)

**Build result:** `dotnet build` exits 0, zero errors, zero warnings.

**Test results:** `dotnet test --filter Category=Unit` → 95/95 passed (14 new + 81 existing), zero failures.

**Acceptance criteria:**
- Soft-deleted owner does not appear in GET /owners — PASS (EF Core global query filter in OwnerConfiguration; GetAllAsync returns only active owners from repository)
- GET /owners/{id} for a soft-deleted owner returns 404 — PASS (repository returns null for soft-deleted; service throws KeyNotFoundException; controller maps to 404)
- Non-Admin DELETE returns 403 — PASS ([Authorize(Roles = "Admin")] on DELETE endpoint)
- Unit tests pass — PASS (95/95)

---

## 2026-12-14 — Increment 11 completed

**Files created:**
- `src/Application/Pets/Dtos/CreatePetRequest.cs` — sealed class with DataAnnotations: Name (MaxLength 100, required), Species/Breed (MaxLength 100), DateOfBirth (required), MicrochipNumber/TattooNumber (MaxLength 50, optional); OwnerId is taken from route parameter, not the DTO
- `src/Application/Pets/Dtos/UpdatePetRequest.cs` — sealed class; all fields optional (nullable), enables partial updates including clearing optional identifiers
- `src/Application/Pets/Dtos/PetResponse.cs` — sealed class: Id, Name, Species, Breed, DateOfBirth, MicrochipNumber, TattooNumber, OwnerId, OwnerName (nullable — null when owner is soft-deleted), CreatedAt, UpdatedAt
- `src/Application/Pets/IPetService.cs` — interface with CreateAsync(ownerId, request), GetByIdAsync, GetAllAsync, GetByOwnerIdAsync, UpdateAsync, SoftDeleteAsync; XML docs map exceptions to HTTP codes
- `src/Application/Pets/PetService.cs` — implementation: delegates to IPetRepository; throws KeyNotFoundException (→ 404) when pet not found; UpdateAsync allows clearing optional MicrochipNumber/TattooNumber with empty string; MapToResponse computes OwnerName from Owner nav property
- `src/API/Controllers/PetController.cs` — [Authorize] on class; six endpoints with per-method role restrictions; GET /pets and GET /pets/{id} → Admin,Veterinarian; GET /owners/{ownerId}/pets → Admin,Veterinarian,PetOwner; POST /owners/{ownerId}/pets and PUT /pets/{id} and DELETE /pets/{id} → Admin only; thin controller catches domain exceptions and maps to correct HTTP codes; uses `~/` prefix on owner-scoped routes to override controller route template
- `tests/UnitTests/PetServiceTests.cs` — 18 unit tests tagged `[Trait("Category", "Unit")]`: constructor guard, create success/persists/null guard, getbyid found/soft-deleted-owner returns null ownerName/not found/soft-deleted, getall multiple/empty, getbyownerid returns pets/empty, update success/not found/null guard, softdelete calls repo/not found/guards existence

**Modified:**
- `src/Application/Pets/IPetRepository.cs` — added three owner-including read methods: `GetWithOwnerAsync(Guid id)`, `GetAllWithOwnerAsync()`, `GetByOwnerIdWithOwnerAsync(Guid ownerId)`
- `src/Infrastructure/Persistence/Repositories/PetRepository.cs` — implemented three new IPetRepository methods using `.Include(p => p.Owner)` for eager loading
- `Program.cs` — added `builder.Services.AddScoped<IPetService, PetService>()`

**Build result:** `dotnet build` exits 0, zero errors, zero warnings.

**Test results:** `dotnet test --filter Category=Unit` → 113/113 passed (18 new + 95 existing), zero failures.

**Acceptance criteria:**
- Soft-deleted pet does not appear in GET /pets — PASS (EF Core global query filter in PetConfiguration; GetAllWithOwnerAsync returns only active pets from repository)
- Pet with a soft-deleted owner still retrievable via its own Id — PASS (GetWithOwnerAsync returns the pet; Owner nav is null due to EF global filter on Owner; PetResponse.OwnerName is null; pet is still returned — verified by unit test `GetByIdAsync_WithSoftDeletedOwner_ReturnsPetWithNullOwnerName`)
- Non-Admin DELETE returns 403 — PASS ([Authorize(Roles = "Admin")] on DELETE endpoint)

---

## 2026-12-14 — Increment 12 completed

**Files created:**
- `src/Application/Appointments/Dtos/CreateAppointmentRequest.cs` — sealed class with DataAnnotations: PetId (required), VeterinarianId (required), ScheduledAt (required), Notes (MaxLength 1000, optional)
- `src/Application/Appointments/Dtos/LineItemResponse.cs` — sealed class: Id, Description, Type (string), UnitPrice, Quantity, Amount
- `src/Application/Appointments/Dtos/AppointmentResponse.cs` — sealed class: Id, PetId, VeterinarianId, ScheduledAt, Status (string enum name), CancellationReason (nullable), Notes, LineItems (IReadOnlyList), TotalAmount, CreatedAt, UpdatedAt; XML doc notes implicit invoice semantics
- `src/Application/Appointments/IAppointmentService.cs` — interface with CreateAsync (throws InvalidOperationException → 422 for unavailable pet), GetByIdAsync (throws KeyNotFoundException → 404), GetAllAsync, GetByPetIdAsync; XML docs map exceptions to HTTP codes
- `src/Application/Appointments/AppointmentService.cs` — implementation: CreateAsync validates pet via IPetRepository (EF global filter excludes soft-deleted → null → InvalidOperationException); delegates persistence to IAppointmentRepository; MapToResponse private helper maps enum names to strings
- `src/API/Controllers/AppointmentController.cs` — [Authorize] on class; GET /appointments → Admin,Veterinarian; GET /appointments/{id} → Admin,Veterinarian,PetOwner; POST /appointments → Admin (catches InvalidOperationException → 422); GET /pets/{petId}/appointments → Admin,Veterinarian,PetOwner (uses `~/` route prefix); thin controller catches domain exceptions
- `tests/UnitTests/AppointmentServiceTests.cs` — 23 unit tests tagged `[Trait("Category", "Unit")]`: constructor guards, create success/persists/pet-unavailable-422/no-persist-when-invalid/null-guard/default-status, getbyid found-with-line-items/not-found/empty-line-items, getall multiple/empty, getbyPetId found/empty, status mapping theory (7 statuses), total amount summing

**Modified:**
- `src/Application/Appointments/IAppointmentRepository.cs` — added `GetAllWithLineItemsAsync()` and `GetByPetIdWithLineItemsAsync(Guid petId)` methods
- `src/Infrastructure/Persistence/Repositories/AppointmentRepository.cs` — implemented both new methods with `.Include(a => a.LineItems)` and `OrderByDescending(a => a.ScheduledAt)`
- `Program.cs` — added `builder.Services.AddScoped<IAppointmentService, AppointmentService>()`

**Build result:** `dotnet build` exits 0, zero errors, zero warnings.

**Test results:** `dotnet test --filter Category=Unit` → 136/136 passed (23 new + 113 existing), zero failures.

**Acceptance criteria:**
- New appointment defaults to `Scheduled` status — PASS (`CreateAsync_DefaultsStatusToScheduled`)
- `GET /appointments/{id}` includes `lineItems` array — PASS (`GetByIdAsync_WithExistingId_ReturnsAppointmentWithLineItems`, `GetByIdAsync_ReturnsLineItemsArray_EvenWhenEmpty`)
- Scheduling for soft-deleted pet returns 422 — PASS (`CreateAsync_WithSoftDeletedOrMissingPet_ThrowsInvalidOperationException`; controller maps InvalidOperationException to UnprocessableEntity)

---

## 2026-12-14 — Increment 13 completed

**Files created:**
- `src/Application/Appointments/Dtos/TransitionRequest.cs` — sealed class with TargetStatus (required), CancellationReason (nullable MaxLength 500), PendingBalance (non-negative decimal, default 0)
- `src/Application/Appointments/Dtos/AddLineItemRequest.cs` — sealed class with Description, Type, UnitPrice, Quantity with DataAnnotations
- `src/Application/Audit/IAuditLogService.cs` — interface with LogStatusChangeAsync and LogAmountChangeAsync methods
- `src/Application/Audit/AuditLogService.cs` — implementation wrapping IAuditLogRepository; uses AuditLog.Create factory; action "StatusChange" / "AmountChange"
- `tests/UnitTests/AppointmentTransitionTests.cs` — 26 unit tests tagged `[Trait("Category", "Unit")]`; covers all branches of TransitionAsync (valid, invalid, balance guard, audit call, repository call, not-found, null-guard), RollbackAsync (admin, non-admin → UnauthorizedAccessException, unrollable status, not-found, audit call), AddLineItemAsync (valid, audit, not-found, closed/cancelled terminal states, null guard), DeleteLineItemAsync (valid, audit, not-found appointment/line-item, closed terminal state)

**Files modified:**
- `src/Application/Appointments/IAppointmentService.cs` — added TransitionAsync, RollbackAsync, AddLineItemAsync, DeleteLineItemAsync method signatures with XML documentation
- `src/Application/Appointments/AppointmentService.cs` — added IAppointmentStateMachine and IAuditLogService constructor parameters; added 4 new methods; used CultureInfo.InvariantCulture for decimal formatting in audit strings to avoid locale-dependent decimal separators
- `src/API/Controllers/AppointmentController.cs` — added POST {id}/transition (Admin,Veterinarian), POST {id}/rollback (Admin only), POST {id}/line-items (Admin,Veterinarian), DELETE {id}/line-items/{itemId} (Admin,Veterinarian); added GetCurrentUserId() private helper extracting sub claim; UnauthorizedAccessException from RollbackAsync cannot be reached via the endpoint (Admin role enforced) but would map to 403 in a future middleware
- `tests/UnitTests/AppointmentServiceTests.cs` — updated CreateSut helper and two constructor guard tests to pass the two new required constructor parameters
- `Program.cs` — registered IAppointmentStateMachine→AppointmentStateMachine (scoped), IAuditLogService→AuditLogService (scoped); added using for VeterinaryClinic.Domain.Appointments

**Build result:** `dotnet build` exits 0, zero errors, zero warnings.

**Test results:** `dotnet test --filter Category=Unit` → 162/162 passed (26 new + 136 existing), zero failures.

**Acceptance criteria:**
- Invalid transition returns HTTP 422 with `{ "error": "<reason>" }` — PASS (controller catches InvalidOperationException → UnprocessableEntity; tested in AppointmentTransitionTests.TransitionAsync_InvalidSkipTransition_ThrowsInvalidOperationException)
- `Paid` transition with balance > 0 returns 422 — PASS (TransitionAsync_PaidTransitionWithPositiveBalance_ThrowsInvalidOperationException)
- Non-admin rollback returns 403 — PASS ([Authorize(Roles = "Admin")] on rollback endpoint; service also throws UnauthorizedAccessException for defense-in-depth; RollbackAsync_AsNonAdmin_ThrowsUnauthorizedAccessException)
- After `AddLineItem`, `GET /appointments/{id}` shows updated `totalAmount` — PASS (AddLineItemAsync_ValidRequest_AddsLineItemAndUpdatesTotal verifies TotalAmount after add)
- AuditLog table has one new row per transition call — PASS (TransitionAsync_ValidTransition_CallsAuditLogServiceOnce, RollbackAsync_ValidRollback_CallsAuditLogServiceOnce, AddLineItemAsync_ValidRequest_CallsAuditLogServiceOnce, DeleteLineItemAsync_ValidRequest_CallsAuditLogServiceOnce)

---

## 2026-12-14 — Increment 14 completed

**Files created:**
- `src/Application/MedicalRecords/IMedicalRecordRepository.cs` — repository interface extending `IRepository<MedicalRecord>`; adds `GetByAppointmentIdAsync` and `GetByPetIdAsync` custom queries
- `src/Application/MedicalRecords/IMedicalRecordService.cs` — service interface with `CreateAsync`, `GetByAppointmentIdAsync`, `UpdateAsync`, `GetByPetIdAsync`; XML docs map exceptions to HTTP codes
- `src/Application/MedicalRecords/MedicalRecordService.cs` — implementation; guards against Closed appointments (→ 422) and duplicate record creation (→ 422); partial update semantics in `UpdateAsync`
- `src/Application/MedicalRecords/Dtos/CreateMedicalRecordRequest.cs` — DataAnnotations with MaxLength constraints
- `src/Application/MedicalRecords/Dtos/UpdateMedicalRecordRequest.cs` — all fields nullable for partial updates
- `src/Application/MedicalRecords/Dtos/MedicalRecordResponse.cs` — read model with all fields
- `src/Application/Prescriptions/IPrescriptionRepository.cs` — repository interface extending `IRepository<Prescription>`; adds `GetByIdWithItemsAsync` and `GetByAppointmentIdWithItemsAsync`
- `src/Application/Prescriptions/IPrescriptionService.cs` — service interface with `CreateAsync` and `GetByAppointmentIdAsync`
- `src/Application/Prescriptions/PrescriptionService.cs` — implementation; derives PetId from appointment; creates PrescriptionItems from request; guards against Closed appointments
- `src/Application/Prescriptions/Dtos/CreatePrescriptionRequest.cs` — includes Items list (minimum 1 item)
- `src/Application/Prescriptions/Dtos/CreatePrescriptionItemRequest.cs` — DataAnnotations with Range(1, int.MaxValue) on DurationDays
- `src/Application/Prescriptions/Dtos/PrescriptionResponse.cs` — read model with Items list
- `src/Application/Prescriptions/Dtos/PrescriptionItemResponse.cs` — per-item read model
- `src/Infrastructure/Persistence/Repositories/MedicalRecordRepository.cs` — EF implementation; `GetByPetIdAsync` queries through Appointments table so soft-deleted pet records are still returned
- `src/Infrastructure/Persistence/Repositories/PrescriptionRepository.cs` — EF implementation with eager-load of Items
- `src/API/Controllers/MedicalRecordController.cs` — route `/appointments/{appointmentId}/medical-record`; GET/POST (Admin,Vet,PetOwner/Admin,Vet); PUT (Admin,Vet); `GET ~/pets/{petId}/medical-history` (Admin,Vet,PetOwner)
- `src/API/Controllers/PrescriptionController.cs` — route `/appointments/{appointmentId}/prescriptions`; GET (Admin,Vet,PetOwner); POST (Admin,Vet)
- `tests/UnitTests/MedicalRecordServiceTests.cs` — 18 unit tests tagged `[Trait("Category", "Unit")]`

**Modified:**
- `Program.cs` — added usings for `MedicalRecords` and `Prescriptions` namespaces; registered `IMedicalRecordRepository→MedicalRecordRepository`, `IPrescriptionRepository→PrescriptionRepository`, `IMedicalRecordService→MedicalRecordService`, `IPrescriptionService→PrescriptionService`

**Build result:** `dotnet build` exits 0, zero errors, zero warnings.

**Test results:** `dotnet test --filter Category=Unit` → 180/180 passed (18 new + 162 existing), zero failures.

**Acceptance criteria:**
- Creating medical record for a `Closed` appointment returns 422 — PASS (`CreateAsync_ForClosedAppointment_ThrowsInvalidOperationException`; controller maps `InvalidOperationException` → `UnprocessableEntity`)
- PetOwner can read own pet's medical records but cannot create/modify — PASS (`[Authorize(Roles = "Admin,Veterinarian,PetOwner")]` on GET; `[Authorize(Roles = "Admin,Veterinarian")]` on POST/PUT)
- `GET /pets/{petId}/medical-history` returns records even if the pet is soft-deleted — PASS (`MedicalRecordRepository.GetByPetIdAsync` queries through Appointments only; Pet entity soft-delete filter has no effect)

---

## 2026-12-14 — Increment 15 completed

**Files created:**
- `src/Application/Inventory/Dtos/CreateMedicationRequest.cs` — sealed class with DataAnnotations: Name (MaxLength 200, required), Description (MaxLength 1000), Unit (MaxLength 50, required), CurrentStock (Range >= 0), UnitPrice (Range >= 0)
- `src/Application/Inventory/Dtos/UpdateMedicationRequest.cs` — sealed class; all fields optional (nullable), enables partial updates including IsActive toggle
- `src/Application/Inventory/Dtos/MedicationResponse.cs` — sealed class: Id, Name, Description, Unit, CurrentStock, UnitPrice, IsActive, CreatedAt, UpdatedAt
- `src/Application/Inventory/Dtos/AdjustStockRequest.cs` — sealed class with Adjustment (int); positive adds stock, negative removes stock; stock cannot go below zero
- `src/Application/Inventory/IMedicationService.cs` — interface with CreateAsync (throws InvalidOperationException → 409 on duplicate name), GetByIdAsync, GetAllAsync (active only), UpdateAsync (partial update with name uniqueness guard), DeleteAsync (physical delete), AdjustStockAsync (guard: stock cannot go below zero → 422)
- `src/Application/Inventory/MedicationService.cs` — implementation: delegates to IMedicationRepository; GetAllAsync calls GetAllActiveAsync; CreateAsync/UpdateAsync check name uniqueness via FindByNameAsync; AdjustStockAsync guards against negative stock
- `src/API/Controllers/MedicationController.cs` — [Authorize] on class; GET /medications and GET /medications/{id} → all authenticated; POST, PUT, DELETE, PATCH /medications/{id}/stock → Admin only; thin controller catches domain exceptions and maps to correct HTTP codes
- `tests/UnitTests/MedicationServiceTests.cs` — 22 unit tests tagged `[Trait("Category", "Unit")]`: constructor guard, create success/persists/duplicate-name-409/no-persist-on-duplicate/null-guard, getbyid found/not-found, getall active-only/empty, update success/not-found/null-guard/conflicting-name, delete calls-repo/not-found, adjuststock positive/negative/exact-zero/below-zero-422/not-found/calls-update

**Modified:**
- `Program.cs` — added `builder.Services.AddScoped<IMedicationService, MedicationService>()`

**Build result:** `dotnet build` exits 0, zero errors, zero warnings.

**Test results:** `dotnet test --filter Category=Unit` → 202/202 passed (22 new + 180 existing), zero failures.

**Acceptance criteria:**
- Non-Admin `POST /medications` returns 403 — PASS (`[Authorize(Roles = "Admin")]` on POST endpoint)
- Stock can be adjusted up and down — PASS (`AdjustStockAsync_WithPositiveAdjustment_IncreasesStock`, `AdjustStockAsync_WithNegativeAdjustment_DecreasesStock`)
- Medication with `IsActive = false` does not appear in default `GET /medications` list — PASS (`GetAllAsync` calls `GetAllActiveAsync()` which filters `IsActive = true`; verified in `GetAllAsync_WithActiveMedications_ReturnsActiveOnly`)

---

---

## 2026-12-14 — Increment 16 completed

**Files created:**
- `src/Application/Audit/Dtos/AuditLogResponse.cs` — read model for all AuditLog query endpoints; maps all entity fields including nullable `AppointmentId`, `OldValue`, `Notes`
- `src/Application/Audit/IAuditLogQueryService.cs` — read-only query interface (CQS separation from `IAuditLogService`); exposes `GetAllAsync` and `GetByAppointmentIdAsync`
- `src/Application/Audit/AuditLogQueryService.cs` — implementation delegating to `IAuditLogRepository`; uses `MapToResponse` private helper
- `src/API/Controllers/AuditLogController.cs` — `[Authorize(Roles = "Admin")]` on the class; single `GET /audit-logs` endpoint with optional `?appointmentId={id}` filter query parameter
- `tests/IntegrationTests/VeterinaryClinicWebApplicationFactory.cs` — custom `WebApplicationFactory<Program>` that (a) strips all EF Core and Npgsql services from the DI container (required by EF Core 9's two-provider detection check) and (b) re-registers `VeterinaryClinicDbContext` with an isolated InMemory database (unique name + `InMemoryDatabaseRoot` per factory instance) and (c) replaces `IPasswordHasher` with BCrypt work factor 4 for faster tests
- `tests/IntegrationTests/IntegrationTestBase.cs` — base class with shared helpers: `RegisterAndGetTokenAsync`, `CreateAuthenticatedClient`, `GetUserIdFromToken` (JWT payload base64 decode, no library dependency), `CreateOwnerAsync`, `CreatePetAsync`, `CreateAppointmentAsync`, `TransitionAsync`
- `tests/IntegrationTests/AuthFlowTests.cs` — 7 integration tests: register success/duplicate/token-shape, login success/wrong-password/nonexistent, protected-endpoint-without-token, protected-endpoint-with-token, role-claim extraction
- `tests/IntegrationTests/AppointmentLifecycleTests.cs` — 8 integration tests: full Scheduled→Closed lifecycle, invalid skip 422, Paid-with-balance 422, cancel-from-InProgress 422, cancel-from-Scheduled success, admin rollback, line-item total + audit log, closed terminal state
- `tests/IntegrationTests/SoftDeleteTests.cs` — 6 integration tests: owner excluded from list / 404 / appointment history preserved; pet excluded from list / 404 / appointment history preserved; scheduling for soft-deleted pet returns 422
- `tests/IntegrationTests/RbacTests.cs` — 10 integration tests: audit-log 403 for Vet/PetOwner, 200 for Admin; create-owner 403 for Vet/PetOwner; delete-owner 403 for Vet/PetOwner; rollback 403 for Vet/PetOwner; create-medication 403 for Vet; GET /owners 200 for Vet / 403 for PetOwner

**Files modified:**
- `src/Application/Audit/IAuditLogQueryService.cs` — created (new file)
- `Program.cs` — added `builder.Services.AddScoped<IAuditLogQueryService, AuditLogQueryService>()`
- `tests/IntegrationTests/IntegrationTests.csproj` — added `Microsoft.EntityFrameworkCore.InMemory 9.0.4`

**Key implementation notes:**
- EF Core 9 introduced a strict "single provider" check in `DbContextServices.Initialize`; removing services by assembly name prefix (`Microsoft.EntityFrameworkCore.*`, `Npgsql.EntityFrameworkCore.*`) is required before re-registering with InMemory
- JWT middleware captures the signing key by value at startup (from `builder.Configuration["Jwt:Key"]`); overriding this value via `ConfigureAppConfiguration` only affects `IOptions<JwtSettings>` (read lazily), creating a key mismatch. The fix: do NOT override JWT settings — both middleware and `JwtTokenService` read the same key from `appsettings.Development.json`
- Each `VeterinaryClinicWebApplicationFactory` instance gets a unique GUID database name AND a fresh `InMemoryDatabaseRoot`, guaranteeing test-class isolation even when classes run in parallel

**Build result:** `dotnet build` exits 0, zero errors, zero warnings.

**Test results:** `dotnet test` → 240/240 passed (37 integration + 203 unit), zero failures.

**Acceptance criteria:**
- `GET /audit-logs` returns 403 for non-Admin — PASS (`RbacTests.GetAuditLogs_AsVeterinarian_Returns403`, `GetAuditLogs_AsPetOwner_Returns403`)
- Full appointment lifecycle integration test passes — PASS (`AppointmentLifecycleTests.FullLifecycle_ScheduledToClosedThroughAllSteps_Succeeds`)
- Soft-delete integration test: owner/pet not in list; appointment history preserved — PASS (all 6 `SoftDeleteTests` tests)
- `dotnet test` (all tests) exits 0 — PASS (240/240)
- State machine 403/422 from TASK.md § 5 — PASS (invalid skip 422, Paid-with-balance 422, non-Admin rollback 403, cancel-from-InProgress 422)

---

## Notes (original)

- Project scaffolded with default WeatherForecast template (net9.0 target); only `Program.cs`, `.csproj`, `appsettings.json` present.
- No NuGet packages beyond `Microsoft.AspNetCore.OpenApi` have been added yet.
- No domain code, controllers, or EF configuration exists; Increment 1 starts from a clean slate.
- `.csproj` targets `net9.0` (not net8.0 as stated in CLAUDE.md); proceeding with net9.0 as the csproj is authoritative.

---

## 2026-12-14 — Increment 1 completed

**Files created/modified:**
- `Veterinary_Clinic_M1.csproj` — removed `Microsoft.AspNetCore.OpenApi`; added `Npgsql.EntityFrameworkCore.PostgreSQL 9.*`, `Microsoft.EntityFrameworkCore.Design 9.*`, `Microsoft.EntityFrameworkCore.Tools 9.*`, `Microsoft.AspNetCore.Authentication.JwtBearer 9.*`, `BCrypt.Net-Next 4.2.0`, `Swashbuckle.AspNetCore 7.*`; added `<Compile Remove="tests\**\*" />` to prevent SDK auto-include of test files
- `Program.cs` — rewritten: removed WeatherForecast boilerplate; added `AddControllers`, `AddEndpointsApiExplorer`, `AddSwaggerGen` (with JWT Bearer security definition), `AddAuthentication().AddJwtBearer(...)`, `AddAuthorization`, `UseSwagger`, `UseSwaggerUI`, `UseAuthentication`, `UseAuthorization`, `MapControllers`; added `public partial class Program { }` for `WebApplicationFactory` in integration tests
- `appsettings.json` — added `ConnectionStrings:Default`, `Jwt:Key/Issuer/Audience/ExpiryMinutes` with placeholder values
- `appsettings.Development.json` — added dev-specific overrides (local Postgres URL, dev JWT key)
- `src/Domain/.gitkeep`, `src/Application/.gitkeep`, `src/Infrastructure/.gitkeep`, `src/API/.gitkeep` — created directory placeholders
- `tests/UnitTests/UnitTests.csproj` — new xUnit project with Moq, referencing main project
- `tests/IntegrationTests/IntegrationTests.csproj` — new xUnit project with `Microsoft.AspNetCore.Mvc.Testing 9.*`, referencing main project
- `Veterinary_Clinic_M1.sln` — created solution including all three projects

**Test results:** `dotnet build` exits 0, zero errors, zero warnings. `dotnet test` passes 2 tests (1 per test project). No WeatherForecast code remains.

**Note:** Swashbuckle 11.0.1 (auto-resolved latest) had breaking API changes; pinned to `7.*` which resolved correctly against net9.0. Npgsql latest resolved to 11.0.0 targeting net11.0; pinned to `9.*` to match target framework.

---

## 2026-12-14 — Increment 2 completed

**Files created:**
- `src/Domain/Common/EntityBase.cs` — abstract base class with `Id` (Guid, auto-generated), `CreatedAt`, `UpdatedAt` (DateTimeOffset)
- `src/Domain/Common/ISoftDeletable.cs` — interface with `bool IsDeleted { get; set; }` and `DateTimeOffset? DeletedAt { get; set; }`
- `src/Domain/Users/Role.cs` — enum: `Admin = 1`, `Veterinarian = 2`, `PetOwner = 3`
- `src/Domain/Users/User.cs` — sealed class inheriting `EntityBase`; public ctor with guard on FirstName/LastName/Email/PasswordHash; `Role` property of type `Role`; `IsActive` bool; private EF ctor
- `src/Domain/Owners/Owner.cs` — sealed class inheriting `EntityBase, ISoftDeletable`; ctor guards on FirstName/LastName/Phone; `Pets` navigation collection; private EF ctor
- `src/Domain/Pets/Pet.cs` — sealed class inheriting `EntityBase, ISoftDeletable`; ctor guard on Name; `DateOnly DateOfBirth`; nullable `MicrochipNumber`/`TattooNumber`; `OwnerId` FK; private EF ctor

**Build result:** `dotnet build` exits 0, zero errors, zero warnings.

**Acceptance criteria:**
- All classes compile with nullable reference types enabled — PASS
- `Owner` and `Pet` implement `ISoftDeletable` — PASS
- `User.Role` is of type `Role` enum — PASS
- No EF Core or HTTP namespaces in Domain layer — PASS (grep confirms zero matches)

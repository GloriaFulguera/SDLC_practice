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
| 6 | EF Core DbContext, entity configurations, and initial migration | pending |
| 7 | Repository interfaces and implementations | pending |
| 8 | JWT authentication and security infrastructure | pending |
| 9 | Auth endpoints (Register and Login) | pending |
| 10 | Owner API (CRUD with soft-delete) | pending |
| 11 | Pet API (CRUD with soft-delete) | pending |
| 12 | Appointment CRUD API | pending |
| 13 | Appointment state transition API and audit log | pending |
| 14 | Medical Record and Prescription API | pending |
| 15 | Medication/Inventory API | pending |
| 16 | AuditLog read API and integration test suite | pending |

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

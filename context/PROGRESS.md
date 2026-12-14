# Progress Tracker — Veterinary Clinic Management System

## 2026-12-09 — Planning Complete

**Total increments:** 16

| # | Increment | Status |
|---|-----------|--------|
| 1 | Project scaffolding, packages, and folder structure | completed |
| 2 | Core domain entities: Owner, Pet, User, and shared base types | pending |
| 3 | Appointment domain entities and AppointmentStatus enum | pending |
| 4 | Medical records, prescriptions, medication, and AuditLog entities | pending |
| 5 | Appointment state machine domain service | pending |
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

---
paths:
  - "appsettings*.json"
  - "src/Infrastructure/**/*.cs"
---

# Configuration & Persistence Rules

- Never commit real database passwords or JWT signing keys to `appsettings.json`; use placeholder values in `appsettings.json` and local overrides in `appsettings.Development.json` or User Secrets.
- Configure all EF Core mappings via dedicated `IEntityTypeConfiguration<T>` classes in `src/Infrastructure/Persistence/Configurations/`.
- Store `Role` and `AppointmentStatus` enums as `int` columns in PostgreSQL; store enum names as strings only inside `AuditLog` entries.
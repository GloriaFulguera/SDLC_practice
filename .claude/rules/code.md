---
paths:
  - "src/**/*.cs"
---

# C# & Architecture Rules

- Use nullable reference types (`#nullable enable` / project-level enabled) and avoid `!` null-forgiving operators unless justified by an explicit guard.
- Keep `src/Domain` completely free of Entity Framework Core, ASP.NET Core, or external infrastructure dependencies.
- Use `DateTimeOffset` (UTC) for all timestamps.
- Map status names consistently: `AppointmentStatus.Scheduled` corresponds to `Appointment` in `TASK.md`, and `AppointmentStatus.CheckedIn` corresponds to `CheckIn`.
- Controllers must remain thin: validate input DTOs, delegate business logic to `Application` services, and return proper HTTP status codes (`401`, `403`, `404`, `409`, `422`).
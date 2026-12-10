# Plan Review — Veterinary Clinic Management System

> Evaluated by plan-evaluator on 2026-12-09.
> Inputs: `TASK.md` (requirements), `context/PLAN.md` (16 increments), `Veterinary_Clinic_M1.csproj`.

---

## Verdict

**READY WITH MINOR CHANGES**

The plan is well-structured, covers the core requirements, respects the layered architecture, and includes unit and integration tests at the right points. Two issues must be resolved before implementing Increment 5 (state machine) and one before Increment 1; the rest are non-blocking clarifications.

---

## Summary

The 16 increments follow a logical bottom-up order (domain → infra → application → API → tests), all required entities are present, audit log and soft-delete semantics are correctly modelled, and every increment has verifiable acceptance criteria. The critical gap is a **cancellation-scope mismatch** between the spec and the plan that would produce incorrect guard logic if implemented as written. A secondary gap is the **initial state naming** divergence. Everything else is a nit or a note.

---

## Findings & Issues

### MEDIUM — Cancellation scope contradicts TASK.md (affects Increment 5)

**TASK.md § 3:** "Cancelled (allowed from any stage **before InProgress**, requires a cancellation reason)"

**PLAN Increment 5:** "Cancellation: allowed from `Scheduled`, `CheckedIn`, `OnHold`, `WaitingForResults`"

`OnHold` and `WaitingForResults` are paused states that originate **from** `InProgress` — they are reachable only after `InProgress` has started. Allowing cancellation from them contradicts the spec. The correct allowed set is `{Scheduled, CheckedIn}` only.

This will produce wrong guard logic and wrong unit-test expectations if implemented as drafted.

**Fix:** In Increment 5, restrict cancellation to `{Scheduled, CheckedIn}`. Remove `OnHold` and `WaitingForResults` from the allowed-cancel set, and update the corresponding unit-test expectations.

---

### MINOR — Initial state name diverges from TASK.md (affects Increments 3, 5, 12, 13)

**TASK.md § 3 main flow:** `Appointment → CheckIn → InProgress → Ready → Paid → Closed`

**PLAN Increment 3:** `AppointmentStatus` names the first state `Scheduled` and the second `CheckedIn`.

The rename is reasonable (more descriptive), but it is undocumented and creates a terminology gap between the spec and the code. If stakeholders or future requirements reference `Appointment` / `CheckIn` by name, traceability is lost.

**Fix (two options — pick one):**
1. Keep `Scheduled`/`CheckedIn` and add a one-line comment in `AppointmentStatus.cs` mapping them to the spec names.
2. Rename to `Scheduled = Appointment` and `CheckedIn = CheckIn` to match spec exactly, and update Increment 5 state machine accordingly.

---

### MINOR — Invoice generation not addressed (affects Increment 12 or 13)

**TASK.md § 2:** "processes payments, issues invoices" is listed as an Admin/Receptionist flow. The plan has no explicit invoice endpoint or DTO. The `AppointmentResponse` with line items functions as an implicit invoice, which may be acceptable for MVP.

**Fix:** Add a note to Increment 12 or 13 clarifying that `GET /appointments/{id}` (with its `lineItems` and `totalAmount`) serves as the invoice response, or add a `GET /appointments/{id}/invoice` alias if a distinct endpoint is desired. No new increment is needed.

---

### MINOR — net9.0 vs .NET 8 discrepancy not resolved in plan

**TASK.md § 4:** "C# / .NET 8 RESTful Web API."  
**`.csproj`:** `<TargetFramework>net9.0</TargetFramework>`

The plan notes this and proceeds with net9.0 as authoritative, but does not record a decision or flag it for stakeholder confirmation. Net 9 is a reasonable practical choice (net8.0 and net9.0 are API-compatible for this stack), but the discrepancy should be explicitly acknowledged.

**Fix:** Add a one-line note to Increment 1's scope: "Proceed with net9.0 (project file); all .NET 8 patterns apply without modification."

---

### NIT — Increment 8 (JWT infra) depends on Increment 7 (Repositories)

The JWT token service has no dependency on repositories — it only needs `User` entity types (available from Increment 2). Declaring a dependency on 7 extends the critical path without necessity: `ITokenService.GenerateToken(User)` can be built as soon as domain entities exist.

**Fix (optional):** Change Increment 8's `Depends on` from `7` to `2` (or `1`). `AuthService` (Increment 9) is the first component that genuinely needs `IUserRepository`.

---

## Recommended Changes (priority order)

| Priority | Change | Increment |
|----------|--------|-----------|
| Required | Restrict cancellation to `{Scheduled, CheckedIn}`; remove OnHold/WaitingForResults from allowed-cancel set; fix unit-test expectations | 5 |
| Recommended | Document or resolve status naming (`Scheduled`/`CheckedIn` vs `Appointment`/`CheckIn`) | 3, 5 |
| Recommended | Clarify invoice coverage — either note that appointment detail serves as invoice or add alias endpoint | 12–13 |
| Optional | Downgrade Increment 8's dependency from 7 → 2 to shorten critical path | 8 |
| Optional | Record the net9.0 decision explicitly in Increment 1 | 1 |

---

## Dimension Scores

| Dimension | Result | Notes |
|-----------|--------|-------|
| Requirements Coverage | PASS with gap | Cancellation-scope mismatch; invoice implicit |
| Scope Discipline | PASS | All out-of-scope items excluded; no scope creep |
| Increment Ordering & Dependencies | PASS | No circular or missing deps; Increment 8 → 7 is heavier than needed |
| Technical Assumptions | PASS with note | net9.0 vs net8.0; PostgreSQL/EF/JWT/RBAC all correct |
| Testability | PASS | Every increment has specific, verifiable acceptance criteria |

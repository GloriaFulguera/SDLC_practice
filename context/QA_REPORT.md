# QA Report — Veterinary Clinic Management System

## Metadata

| Field | Value |
|-------|-------|
| **Date** | 2026-12-17 |
| **Tested version** | `6f998260106f30fa8657c572468cab51f4d95587` |
| **Branch** | `feat/module-2-implementation` |
| **Environment** | Windows 11 Pro 10.0.26300, .NET 9, PostgreSQL |
| **Base URL** | `http://localhost:5220` |
| **Testing method** | curl (Playwright MCP unavailable — Chrome binary not found at `C:\Users\Glorupc\AppData\Local\Google\Chrome\Application\chrome.exe`; all tests executed via HTTP requests) |
| **Artifacts** | `context/qa-artifacts/20261217-023500/` |

---

## Environment Verification

- Application reachable at `http://localhost:5220/swagger`: YES
- Swagger spec available at `/swagger/v1/swagger.json`: YES
- Authentication endpoints functional (register/login): YES

---

## Passed Flows

### Authentication
| Test | Result |
|------|--------|
| `POST /auth/register` new user (Admin) | PASS — 201 with JWT |
| `POST /auth/register` new user (Veterinarian) | PASS — 201 with JWT |
| `POST /auth/register` new user (PetOwner) | PASS — 201 with JWT |
| `POST /auth/register` duplicate email | PASS — 409 Conflict |
| `POST /auth/login` correct credentials | PASS — 200 with JWT |
| `POST /auth/login` wrong password | PASS — 401 Unauthorized |
| `POST /auth/login` nonexistent email | PASS — 401 Unauthorized |
| `POST /auth/register` password too short (< 8 chars) | PASS — 400 Bad Request |
| Accessing protected endpoint without JWT | PASS — 401 Unauthorized |

### RBAC Checks
| Test | Result |
|------|--------|
| `GET /owners` as Veterinarian | PASS — 200 OK |
| `GET /owners` as PetOwner | PASS — 403 Forbidden |
| `POST /owners` as Veterinarian | PASS — 403 Forbidden |
| `POST /owners` as PetOwner | PASS — 403 Forbidden |
| `PUT /owners/{id}` as Veterinarian | PASS — 403 Forbidden |
| `DELETE /owners/{id}` as Veterinarian | PASS — 403 Forbidden |
| `POST /appointments` as Veterinarian | PASS — 403 Forbidden |
| `POST /appointments/{id}/rollback` as Veterinarian | PASS — 403 Forbidden |
| `GET /audit-logs` as Veterinarian | PASS — 403 Forbidden |
| `GET /audit-logs` as PetOwner | PASS — 403 Forbidden |
| `GET /audit-logs` as Admin | PASS — 200 OK |
| `POST /medications` as Veterinarian | PASS — 403 Forbidden |
| `GET /pets` as PetOwner | PASS — 403 Forbidden |
| `GET /owners/{id}/pets` as PetOwner | PASS — 200 OK |
| `GET /appointments/{id}` (all roles have access) | PASS — 200 OK |
| `POST /appointments/{id}/prescriptions` as PetOwner | PASS — 403 Forbidden |
| `GET /appointments/{id}/prescriptions` as PetOwner | PASS — 200 OK |
| `POST /appointments/{id}/medical-record` as PetOwner | PASS — 403 Forbidden |
| `GET /appointments/{id}/medical-record` as PetOwner | PASS — 200 OK |

### Owners CRUD and Soft-Delete
| Test | Result |
|------|--------|
| `POST /owners` creates owner | PASS — 201 Created |
| `GET /owners` lists active owners | PASS — 200 OK |
| `PUT /owners/{id}` updates owner | PASS — 200 OK |
| `DELETE /owners/{id}` soft-deletes owner | PASS — 204 No Content |
| Soft-deleted owner absent from `GET /owners` list | PASS |
| `GET /owners/{id}` for soft-deleted owner | PASS — 404 Not Found |

### Pets CRUD and Soft-Delete
| Test | Result |
|------|--------|
| `POST /owners/{ownerId}/pets` creates pet | PASS — 201 Created |
| `GET /pets` lists active pets | PASS — 200 OK |
| `DELETE /pets/{id}` soft-deletes pet | PASS — 204 No Content |
| Soft-deleted pet absent from `GET /pets` list | PASS |
| `GET /pets/{id}` for soft-deleted pet | PASS — 404 Not Found |
| Appointment history preserved after owner + pet soft-delete | PASS |
| Scheduling appointment for soft-deleted pet | PASS — 422 Unprocessable Entity |

### Appointment Lifecycle (State Machine)
| Test | Result |
|------|--------|
| Create appointment (defaults to Scheduled) | PASS — 201 Created |
| `Scheduled -> CheckedIn` valid transition | PASS — 200 OK |
| `CheckedIn -> InProgress` valid transition | PASS — 200 OK |
| `InProgress -> Ready` valid transition | PASS — 200 OK |
| `Ready -> Paid` (zero balance) | PASS — 200 OK |
| `Paid -> Closed` | PASS — 200 OK |
| `Scheduled -> Paid` (skip steps) | PASS — 422 (error message correct) |
| `InProgress -> Cancelled` | PASS — 422 (error message correct) |
| `OnHold -> Cancelled` | PASS — 422 (error message correct) |
| `OnHold -> WaitingForResults` | PASS — 422 (error message correct) |
| `Cancelled -> CheckedIn` (terminal state) | PASS — 422 (error message correct) |
| `Closed -> any` (terminal state) | PASS — 422 (error message correct) |
| `Ready -> Paid` with positive balance | PASS — 422 (correct guard) |
| `Scheduled -> Cancelled` with reason | PASS — 200, reason stored |
| `Scheduled -> Cancelled` without reason | PASS — 422 (requires reason) |
| `CheckedIn -> Cancelled` with reason | PASS — 200 |
| `InProgress -> OnHold` | PASS — 200 OK |
| `InProgress -> WaitingForResults` | PASS — 200 OK |
| `OnHold -> InProgress` (resume) | PASS — 200 OK |
| `WaitingForResults -> InProgress` (resume) | PASS — 200 OK |
| Admin rollback `Ready -> InProgress` | PASS — 200 OK |
| Non-admin rollback | PASS — 403 Forbidden |
| Rollback from `Closed` | PASS — 422 Unprocessable Entity |
| `TransitionRequest.pendingBalance` negative value | PASS — 400 Bad Request (validation) |

### Line Items
| Test | Result |
|------|--------|
| Add line item to appointment | PASS — 201, TotalAmount updated |
| Add second line item, TotalAmount accumulates | PASS |
| Delete line item, TotalAmount decreases | PASS — 204 No Content |
| Add line item to Closed appointment | PASS — 422 |
| Add line item to Cancelled appointment | PASS — 422 |
| Audit log has AmountChange entry after each add | PASS |

### Audit Log
| Test | Result |
|------|--------|
| `GET /audit-logs` returns all entries (Admin) | PASS — 200 OK |
| `GET /audit-logs?appointmentId={id}` filters by appointment | PASS |
| StatusChange entries recorded for each transition | PASS |
| Rollback entries recorded in audit log | PASS |
| AmountChange entries recorded for each line-item add/remove | PASS |

### Medication / Inventory
| Test | Result |
|------|--------|
| `POST /medications` creates medication (Admin) | PASS — 201 Created |
| `POST /medications` duplicate name | PASS — 409 Conflict |
| `POST /medications` as Veterinarian | PASS — 403 Forbidden |
| `GET /medications` returns active only | PASS |
| `PATCH /medications/{id}/stock` stock increase | PASS |
| `PATCH /medications/{id}/stock` stock decrease | PASS |
| `PATCH /medications/{id}/stock` stock below zero | PASS — 422 |
| `PUT /medications/{id}` deactivate medication | PASS |
| Inactive medication absent from `GET /medications` list | PASS |
| Inactive medication still accessible by ID | PASS — 200 |
| `DELETE /medications/{id}` physical delete (Admin) | PASS — 204 |
| Get deleted medication by ID | PASS — 404 |

### Medical Records
| Test | Result |
|------|--------|
| `POST .../medical-record` with correct VeterinarianId (Vet) | PASS — 201 Created |
| `GET .../medical-record` (PetOwner) | PASS — 200 OK |
| `POST .../medical-record` as PetOwner | PASS — 403 Forbidden |
| Duplicate medical record for same appointment | PASS — 422 |
| Medical record for Closed appointment | PASS — 422 |
| `PUT .../medical-record` for Closed appointment | PASS — 422 |
| `GET /pets/{petId}/medical-history` | PASS — returns records |

### Prescriptions
| Test | Result |
|------|--------|
| `POST .../prescriptions` with correct VeterinarianId (Vet) | PASS — 201 Created |
| `GET .../prescriptions` (PetOwner) | PASS — 200 OK |
| `POST .../prescriptions` as PetOwner | PASS — 403 Forbidden |
| `POST .../prescriptions` with empty items array | PASS — 400 (validation) |
| `POST .../prescriptions` for Closed appointment | PASS — 422 |

### Input Validation
| Test | Result |
|------|--------|
| `POST /owners` with missing required fields | PASS — 400 Bad Request |
| `POST /auth/login` with invalid email format | PASS — 400 Bad Request |
| `POST /auth/register` password too short | PASS — 400 Bad Request |
| `TransitionRequest` negative `pendingBalance` | PASS — 400 Bad Request |

---

## Failed Flows (Bugs Found)

### BUG-001 (P2) — 500 on missing/empty VeterinarianId in medical records and prescriptions

`POST /appointments/{id}/medical-record` and `POST /appointments/{id}/prescriptions` return HTTP 500 when `veterinarianId` is omitted from the body or set to `Guid.Empty`. Expected: HTTP 400.

Curl reproduction:
```
POST http://localhost:5220/appointments/{id}/medical-record
Authorization: Bearer <vet_token>
Content-Type: application/json

{ "anamnesis": "...", "diagnosis": "...", "treatmentPlan": "..." }
```
→ HTTP 500 (FK constraint violation at DB level, stack trace in response body)

### BUG-002 (P2) — Register accepts out-of-range Role enum values

`POST /auth/register` with `role: 99` returns HTTP 201 and creates a user. Expected: HTTP 400.

Curl reproduction:
```
POST http://localhost:5220/auth/register
Content-Type: application/json

{ "firstName":"T","lastName":"U","email":"x@y.com","password":"Pass1234!","role":99 }
```
→ HTTP 201, JWT contains `role: "99"`, user has no access but account was created.

### BUG-003 (P3) — Add line item accepts invalid LineItemType enum values

`POST /appointments/{id}/line-items` with `type: 99` returns HTTP 201 and stores the invalid value. Expected: HTTP 400.

Curl reproduction:
```
POST http://localhost:5220/appointments/{id}/line-items
Authorization: Bearer <admin_token>
Content-Type: application/json

{ "description": "...", "type": 99, "unitPrice": 10, "quantity": 1 }
```
→ HTTP 201, line item stored with `"type": "99"` in the database.

---

## NOT RUN / Out of Scope

| Flow | Reason |
|------|--------|
| Swagger UI visual inspection (initial run) | Playwright MCP browser unavailable — Chrome binary not found at the configured path (`C:\Users\Glorupc\AppData\Local\Google\Chrome\Application\chrome.exe`); all flows covered by curl instead |
| External payment gateway flows | Out of scope per TASK.md § 6 |
| Email/SMS reminder flows | Out of scope per TASK.md § 6 |
| Binary file upload (X-rays/photos) | Out of scope per TASK.md § 6 |
| Concurrent access / race conditions | Not tested (requires load testing tooling) |
| JWT expiry enforcement | Not tested (token lifetime is configurable; waiting 2 hours is impractical in a manual session) |

---

## Observations (Not Bugs, but Worth Noting)

1. **Rollback entries in audit log are indistinguishable from forward transitions.** The audit log records rollback events using `Action: StatusChange` with no note or flag distinguishing them from normal forward transitions. The TASK.md only requires that rollbacks be recorded, so this is not a defect, but adding a `notes` field (e.g., `"Rollback by Admin"`) would improve auditability.

2. **`TransitionRequest` with invalid `TargetStatus` (e.g., 99) returns 422 instead of 400.** The state machine correctly rejects the transition with an error message like `"Transition from InProgress to 99 is not permitted."`, but showing the raw integer `99` as a status name in the error is confusing. HTTP 400 with a validation message would be cleaner.

3. **`VeterinarianId` in medical record and prescription requests requires the caller to know the vet's user ID.** The design could derive this automatically from the appointment's `VeterinarianId` field (or from the JWT `sub` claim of the authenticated vet), reducing error-prone manual ID entry.

---

---

# Re-Verification Run — BUG-001, BUG-002, BUG-003

## Metadata

| Field | Value |
|-------|-------|
| **Date** | 2026-12-23 |
| **Tested version** | `6f998260106f30fa8657c572468cab51f4d95587` (working tree — unstaged fixes applied) |
| **Branch** | `feat/module-2-implementation` |
| **Environment** | Windows 11 Pro 10.0.26300, .NET 9, PostgreSQL |
| **Base URL** | `http://localhost:5220` |
| **Testing method** | Playwright MCP (Chromium v1243) + curl for supplementary evidence |
| **Artifacts** | `context/qa-artifacts/20261223-004840/` |

## Summary

| Bug | Priority | Fix Status | Verification Result |
|-----|----------|------------|---------------------|
| BUG-001 (omitted `veterinarianId`) | P2 | Partial | PASS — HTTP 400 returned correctly |
| BUG-001 (`Guid.Empty` `veterinarianId`) | P2 | Not fixed | FAIL — HTTP 500 still returned; see BUG-004 |
| BUG-002 (invalid `role` enum value) | P2 | Fixed | PASS — HTTP 400 with correct error message |
| BUG-003 (invalid `LineItemType` enum value) | P3 | Fixed | PASS — HTTP 400 with correct error message |

## BUG-002 Verification

**Result: PASS (VERIFIED FIXED)**

Endpoint: `POST /auth/register`
Payload: `{ "firstName":"Test","lastName":"User","email":"bug002swag@example.com","password":"Password123!","role":99 }`

Actual response (HTTP 400):
```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "Role": ["Role must be a valid value (1 = Admin, 2 = Veterinarian, 3 = PetOwner)."] }
}
```

Also confirmed: `role: 0` returns HTTP 400. Valid `role: 2` (Veterinarian) returns HTTP 201 with JWT.

Screenshot: `context/qa-artifacts/20261223-004840/bug002-register-role99-response2.png`

## BUG-003 Verification

**Result: PASS (VERIFIED FIXED)**

Endpoint: `POST /appointments/ec253c56-2c40-4529-a67a-d5383b390b5e/line-items`
Payload: `{ "description": "Invalid type test", "type": 99, "unitPrice": 10.00, "quantity": 1 }`

Actual response (HTTP 400):
```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "Type": ["Type must be a valid value (1 = Service, 2 = Medication)."] }
}
```

Also confirmed: `type: 0` returns HTTP 400. Valid `type: 1` (Service) returns HTTP 201.

## BUG-001 Verification

**Sub-case A (omitted `veterinarianId`): PASS (VERIFIED FIXED)**

Endpoint: `POST /appointments/ec253c56-2c40-4529-a67a-d5383b390b5e/medical-record`
Payload: `{ "anamnesis": "...", "diagnosis": "...", "treatmentPlan": "..." }` (no `veterinarianId`)

Actual response (HTTP 400):
```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "VeterinarianId": ["The VeterinarianId field is required."] }
}
```

Same fix confirmed for `POST /appointments/{id}/prescriptions` (omitted `veterinarianId` → HTTP 400).

Screenshot: `context/qa-artifacts/20261223-004840/bug001a-missing-vetid-response2.png`

**Sub-case B (`Guid.Empty` `veterinarianId`): FAIL (NOT FIXED)**

Endpoint: `POST /appointments/ec253c56-2c40-4529-a67a-d5383b390b5e/medical-record`
Payload: `{ "veterinarianId": "00000000-0000-0000-0000-000000000000", "anamnesis": "...", "diagnosis": "...", "treatmentPlan": "..." }`

Actual response (HTTP 500):
```
System.ArgumentException: VeterinarianId must be a non-empty GUID. (Parameter 'request')
   at VeterinaryClinic.Application.MedicalRecords.MedicalRecordService.CreateAsync(...)
   at VeterinaryClinic.API.Controllers.MedicalRecordController.Create(...)
   ...
```

Root cause: `ArgumentException` from service layer not caught by `MedicalRecordController.Create` (or `PrescriptionController.Create`). These controllers only catch `KeyNotFoundException` and `InvalidOperationException`. Logged as **BUG-004**.

Screenshot: `context/qa-artifacts/20261223-004840/bug001b-guid-empty-response.png`

## New Bug Discovered

### BUG-004 (P2) — `Guid.Empty` veterinarianId causes HTTP 500 (ArgumentException not caught by controller)

Residual from incomplete BUG-001 fix. The service-layer guard is in place but neither `MedicalRecordController.Create` nor `PrescriptionController.Create` catches `ArgumentException`. Full details in `context/BUGS.md` under BUG-004.

Fix: Add `catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }` to the affected controller actions, or add a custom `[ValidGuid]` data annotation to the DTO property.

---

# Re-Verification Run — BUG-001 (Sub-case B) / BUG-004

## Metadata

| Field | Value |
|-------|-------|
| **Date** | 2026-12-22 |
| **Tested version** | `6f998260106f30fa8657c572468cab51f4d95587` (working tree — fix applied to both controllers) |
| **Branch** | `feat/module-2-implementation` |
| **Environment** | Windows 11 Pro 10.0.26300, .NET 9, PostgreSQL |
| **Base URL** | `http://localhost:5220` |
| **Testing method** | Playwright MCP (Chromium) + curl |
| **Artifacts** | `context/qa-artifacts/20261222-120000/` |
| **Test appointment** | `0a8641ca-5939-4930-afa6-ac2934e9aa5b` (InProgress status, created for this run) |

## Summary

| Test case | Endpoint | Payload | Expected | Actual | Result |
|-----------|----------|---------|----------|--------|--------|
| BUG-001 Sub-case A — omitted `veterinarianId` | `POST /appointments/{id}/medical-record` | No `veterinarianId` field | HTTP 400 | HTTP 400 `{"VeterinarianId":["The VeterinarianId field is required."]}` | PASS |
| BUG-001 Sub-case A — omitted `veterinarianId` | `POST /appointments/{id}/prescriptions` | No `veterinarianId` field | HTTP 400 | HTTP 400 `{"VeterinarianId":["The VeterinarianId field is required."]}` | PASS |
| BUG-001 Sub-case B / BUG-004 — `Guid.Empty` `veterinarianId` | `POST /appointments/{id}/medical-record` | `veterinarianId: "00000000-0000-0000-0000-000000000000"` | HTTP 400 | HTTP 400 `{"error":"VeterinarianId must be a non-empty GUID. (Parameter 'request')"}` | PASS |
| BUG-001 Sub-case B / BUG-004 — `Guid.Empty` `veterinarianId` | `POST /appointments/{id}/prescriptions` | `veterinarianId: "00000000-0000-0000-0000-000000000000"` | HTTP 400 | HTTP 400 `{"error":"VeterinarianId must be a non-empty GUID. (Parameter 'request')"}` | PASS |

All four sub-cases pass. BUG-001 status updated to `verified`. BUG-004 status updated to `verified`.

## BUG-001 Sub-case A — Omitted VeterinarianId (Regression Check)

**Result: PASS**

`POST /appointments/0a8641ca-5939-4930-afa6-ac2934e9aa5b/medical-record`
Payload: `{"anamnesis":"Routine checkup","diagnosis":"Healthy","treatmentPlan":"No treatment needed"}`

Response (HTTP 400):
```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "VeterinarianId": ["The VeterinarianId field is required."] }
}
```

Same result confirmed for `POST /appointments/{id}/prescriptions` (omitted `veterinarianId`).

Screenshot: `context/qa-artifacts/20261222-120000/07-bug001a-medical-record-400-omitted.png`

## BUG-001 Sub-case B / BUG-004 — Guid.Empty VeterinarianId

**Result: PASS (VERIFIED FIXED)**

`POST /appointments/0a8641ca-5939-4930-afa6-ac2934e9aa5b/medical-record`
Payload: `{"veterinarianId":"00000000-0000-0000-0000-000000000000","anamnesis":"Routine checkup","diagnosis":"Healthy","treatmentPlan":"No treatment needed"}`

Response (HTTP 400):
```json
{ "error": "VeterinarianId must be a non-empty GUID. (Parameter 'request')" }
```

`POST /appointments/0a8641ca-5939-4930-afa6-ac2934e9aa5b/prescriptions`
Payload: `{"veterinarianId":"00000000-0000-0000-0000-000000000000","items":[{"medicationName":"Amoxicillin","dosage":"500mg","frequency":"Twice daily","durationDays":7}]}`

Response (HTTP 400):
```json
{ "error": "VeterinarianId must be a non-empty GUID. (Parameter 'request')" }
```

Fix confirmed in source: `catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }` present in both `MedicalRecordController.Create` (line 87-90, `src/API/Controllers/MedicalRecordController.cs`) and `PrescriptionController.Create` (line 79-82, `src/API/Controllers/PrescriptionController.cs`).

Screenshots:
- `context/qa-artifacts/20261222-120000/04-bug001b-medical-record-400.png` (Swagger UI — medical-record 400 response with Guid.Empty)
- `context/qa-artifacts/20261222-120000/06-bug001b-prescription-400.png` (Swagger UI — prescriptions 400 response with Guid.Empty)

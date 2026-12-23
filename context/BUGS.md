# BUGS — Veterinary Clinic Management System

---

## BUG-001

| Field | Value |
|-------|-------|
| **ID** | BUG-001 |
| **Priority** | P2 |
| **Status** | verified |
| **Affected version** | `6f998260106f30fa8657c572468cab51f4d95587` (feat/module-2-implementation) |
| **Affected endpoints** | `POST /appointments/{id}/medical-record`, `POST /appointments/{id}/prescriptions` |

### Description

When `veterinarianId` is omitted from the request body or set to `Guid.Empty` (`00000000-0000-0000-0000-000000000000`), both endpoints return HTTP 500 (Internal Server Error) instead of HTTP 400 (Bad Request). An Npgsql `PostgresException` with FK violation is propagated to the caller, potentially exposing internal implementation details.

### Root Cause

`[Required]` applied to a non-nullable `Guid` property (`Guid VeterinarianId`) does not prevent `Guid.Empty` from passing model validation, because `Guid` is a value type and always has a value (never null). When the JSON body omits `veterinarianId`, model binding assigns `Guid.Empty`, which then fails the foreign-key constraint `FK_medical_records_users_VeterinarianId` (and the equivalent constraint in prescriptions) at the database level, resulting in an unhandled `DbUpdateException` → 500.

The same flaw is in `CreateMedicalRecordRequest.VeterinarianId` and `CreatePrescriptionRequest.VeterinarianId`.

### Reproduction Steps

1. Register and log in as a Veterinarian to get a JWT token.
2. Ensure at least one appointment exists in a non-Closed status (e.g., `InProgress`).
3. `POST /appointments/{id}/medical-record` with the following body (VeterinarianId omitted):
   ```json
   {
     "anamnesis": "Routine checkup",
     "diagnosis": "Healthy",
     "treatmentPlan": "No treatment needed"
   }
   ```
4. Observe HTTP 500 — expected HTTP 400 with a validation error.

Identical reproduction applies to `POST /appointments/{id}/prescriptions` by omitting `veterinarianId`.

### Expected Behavior

HTTP 400 Bad Request with a validation error body such as:
```json
{ "errors": { "VeterinarianId": ["VeterinarianId must be a non-empty GUID."] } }
```

### Actual Behavior

HTTP 500 Internal Server Error with the full Npgsql/EF stack trace in the response body.

### Fix Guidance

Change `Guid VeterinarianId` to `Guid? VeterinarianId` in both DTOs and keep `[Required]` (which will then block null), **or** add a custom `[ValidGuid]` data annotation that rejects `Guid.Empty`. The service layer should also guard against `Guid.Empty` values before attempting persistence.

### Verification Notes (2026-12-23 — initial partial verification)

Verified on git HEAD `6f998260106f30fa8657c572468cab51f4d95587` (working tree with unstaged fixes).

**Sub-case A — omitted `veterinarianId` (null): FIXED.**
Both `POST /appointments/{id}/medical-record` and `POST /appointments/{id}/prescriptions` now return HTTP 400 with `{"VeterinarianId":["The VeterinarianId field is required."]}` when the field is absent from the JSON body. This works because `VeterinarianId` was changed to `Guid?` and `[Required]` now rejects the null value at model-binding level.

**Sub-case B — `veterinarianId` = `Guid.Empty`: FIXED.**
`catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }` added to `MedicalRecordController.Create` and `PrescriptionController.Create` (before the existing `KeyNotFoundException` catch). Controller-level regression tests added in `tests/UnitTests/MedicalRecordControllerTests.cs` and `tests/UnitTests/PrescriptionControllerTests.cs`. All 223 unit tests pass.

Artifacts: `context/qa-artifacts/20261223-004840/bug001a-missing-vetid-response2.png` (400 for omitted), `context/qa-artifacts/20261223-004840/bug001b-guid-empty-response.png` (500 for Guid.Empty — pre-fix).

### Verification Notes (2026-12-22 — full re-verification after BUG-004 fix applied)

Re-verified on git HEAD `6f998260106f30fa8657c572468cab51f4d95587` (working tree with unstaged fixes, including `catch (ArgumentException)` added to both controllers).

**Sub-case A — omitted `veterinarianId`: PASS (VERIFIED FIXED)**

Endpoint: `POST /appointments/{id}/medical-record`
Payload: `{"anamnesis":"Routine checkup","diagnosis":"Healthy","treatmentPlan":"No treatment needed"}` (no `veterinarianId`)
Actual response (HTTP 400):
```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "VeterinarianId": ["The VeterinarianId field is required."] }
}
```

Same result confirmed for `POST /appointments/{id}/prescriptions` (omitted `veterinarianId` → HTTP 400 with same validation error).

Screenshot: `context/qa-artifacts/20261222-120000/07-bug001a-medical-record-400-omitted.png`

**Sub-case B — `veterinarianId` = `Guid.Empty`: PASS (VERIFIED FIXED)**

Endpoint: `POST /appointments/{id}/medical-record`
Payload: `{"veterinarianId":"00000000-0000-0000-0000-000000000000","anamnesis":"Routine checkup","diagnosis":"Healthy","treatmentPlan":"No treatment needed"}`
Actual response (HTTP 400):
```json
{ "error": "VeterinarianId must be a non-empty GUID. (Parameter 'request')" }
```

Endpoint: `POST /appointments/{id}/prescriptions`
Payload: `{"veterinarianId":"00000000-0000-0000-0000-000000000000","items":[{"medicationName":"Amoxicillin","dosage":"500mg","frequency":"Twice daily","durationDays":7}]}`
Actual response (HTTP 400):
```json
{ "error": "VeterinarianId must be a non-empty GUID. (Parameter 'request')" }
```

Both endpoints now return HTTP 400 — no HTTP 500. The `catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }` guard in both `MedicalRecordController.Create` and `PrescriptionController.Create` is confirmed effective.

Screenshots:
- `context/qa-artifacts/20261222-120000/04-bug001b-medical-record-400.png` (Swagger UI — medical-record 400 response)
- `context/qa-artifacts/20261222-120000/06-bug001b-prescription-400.png` (Swagger UI — prescriptions 400 response)

---

## BUG-002

| Field | Value |
|-------|-------|
| **ID** | BUG-002 |
| **Priority** | P2 |
| **Status** | verified |
| **Affected version** | `6f998260106f30fa8657c572468cab51f4d95587` (feat/module-2-implementation) |
| **Affected endpoint** | `POST /auth/register` |

### Description

Registering with an out-of-range `role` value (any integer not defined in the `Role` enum, e.g., `99`) returns HTTP 201 and creates a user account. The JWT token for that user contains `role: 99`, which does not match any RBAC policy, so the account has no access — but the registration should have been rejected with HTTP 400.

### Root Cause

The `RegisterRequest.Role` property is typed as the `Role` enum (backed by `int`). Without an `[EnumDataType]` data annotation, ASP.NET Core model binding accepts any integer value that fits in the underlying numeric type. The enum value `99` has no declared name but is structurally valid as an integer cast to the enum type, so it passes model validation and is persisted.

### Reproduction Steps

1. `POST /auth/register` with:
   ```json
   {
     "firstName": "Test",
     "lastName": "User",
     "email": "badRole@example.com",
     "password": "Password123!",
     "role": 99
   }
   ```
2. Observe HTTP 201 — expected HTTP 400.
3. Decode the returned JWT: the `role` claim will be `"99"`.
4. Confirm the account cannot access any role-restricted endpoint (all return 403), confirming the account is essentially a ghost user.

### Expected Behavior

HTTP 400 Bad Request with a validation error indicating `role` must be one of the valid enum values (1 = Admin, 2 = Veterinarian, 3 = PetOwner).

### Actual Behavior

HTTP 201 Created. The user account is stored with the invalid role; the JWT contains `role: 99`.

### Fix Guidance

Add `[EnumDataType(typeof(Role))]` to `RegisterRequest.Role`, or validate the range explicitly using `[Range(1, 3)]`.

### Verification Notes (2026-12-23)

Verified on git HEAD `6f998260106f30fa8657c572468cab51f4d95587` (working tree with unstaged fixes).

**VERIFIED FIXED.** `POST /auth/register` with `role: 99` now returns HTTP 400 with:
```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "Role": ["Role must be a valid value (1 = Admin, 2 = Veterinarian, 3 = PetOwner)."] }
}
```
Also confirmed `role: 0` returns HTTP 400. Valid `role: 2` (Veterinarian) correctly returns HTTP 201 with a JWT.

Fix applied: `[EnumDataType(typeof(Role), ErrorMessage = "Role must be a valid value (1 = Admin, 2 = Veterinarian, 3 = PetOwner).")]` added to `RegisterRequest.Role` in `src/Application/Auth/Dtos/RegisterRequest.cs`.

Artifacts: `context/qa-artifacts/20261223-004840/bug002-register-role99-response2.png` (shows HTTP 400 response in Swagger UI).

---

## BUG-003

| Field | Value |
|-------|-------|
| **ID** | BUG-003 |
| **Priority** | P3 |
| **Status** | verified |
| **Affected version** | `6f998260106f30fa8657c572468cab51f4d95587` (feat/module-2-implementation) |
| **Affected endpoint** | `POST /appointments/{id}/line-items` |

### Description

Submitting an invalid `type` value for a line item (any integer not in the `LineItemType` enum, e.g., `99`) returns HTTP 201 and stores the invalid value. The response shows `"type": "99"` for the created line item, polluting the appointment's line-items collection with data that cannot be meaningfully interpreted by the domain.

### Root Cause

Same root cause as BUG-002: the `AddLineItemRequest.Type` property is typed as `LineItemType` (enum) without an `[EnumDataType]` annotation, so out-of-range integers pass model binding and reach the domain layer without validation.

### Reproduction Steps

1. Log in as Admin or Veterinarian.
2. Ensure an appointment exists in a non-terminal status.
3. `POST /appointments/{id}/line-items` with:
   ```json
   {
     "description": "Invalid type test",
     "type": 99,
     "unitPrice": 10.00,
     "quantity": 1
   }
   ```
4. Observe HTTP 201 — expected HTTP 400.
5. The response body includes `"type": "99"` for the added line item.

### Expected Behavior

HTTP 400 Bad Request with a validation error indicating `type` must be 1 (Service) or 2 (Medication).

### Actual Behavior

HTTP 201 Created. The line item is persisted with `type = 99`.

### Fix Guidance

Add `[EnumDataType(typeof(LineItemType))]` to `AddLineItemRequest.Type`.

### Verification Notes (2026-12-23)

Verified on git HEAD `6f998260106f30fa8657c572468cab51f4d95587` (working tree with unstaged fixes).

**VERIFIED FIXED.** `POST /appointments/{id}/line-items` with `type: 99` now returns HTTP 400 with:
```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "Type": ["Type must be a valid value (1 = Service, 2 = Medication)."] }
}
```
Also confirmed `type: 0` returns HTTP 400. Valid `type: 1` (Service) correctly returns HTTP 201 with the new line item.

Fix applied: `[EnumDataType(typeof(LineItemType), ErrorMessage = "Type must be a valid value (1 = Service, 2 = Medication).")]` added to `AddLineItemRequest.Type` in `src/Application/Appointments/Dtos/AddLineItemRequest.cs`.

---

## BUG-004

| Field | Value |
|-------|-------|
| **ID** | BUG-004 |
| **Priority** | P2 |
| **Status** | verified |
| **Affected version** | `6f998260106f30fa8657c572468cab51f4d95587` (feat/module-2-implementation) |
| **Affected endpoints** | `POST /appointments/{id}/medical-record`, `POST /appointments/{id}/prescriptions` |

### Description

Sending `"veterinarianId": "00000000-0000-0000-0000-000000000000"` (i.e., `Guid.Empty`) to either endpoint returns HTTP 500 (Internal Server Error) with a full `System.ArgumentException` stack trace in the response body. This is a residual from the BUG-001 fix: the service-layer guard was added but the controller does not catch `ArgumentException` and translate it to HTTP 400.

### Root Cause

`MedicalRecordService.CreateAsync` and `PrescriptionService.CreateAsync` both throw `ArgumentException("VeterinarianId must be a non-empty GUID.")` when `Guid.Empty` is passed. However, `MedicalRecordController.Create` and `PrescriptionController.Create` only catch `KeyNotFoundException` (→ 404) and `InvalidOperationException` (→ 422). `ArgumentException` is not in the catch list and therefore propagates unhandled to ASP.NET Core's developer exception middleware, which returns HTTP 500 with the full stack trace (including local file paths).

### Reproduction Steps

1. Log in as a Veterinarian or Admin to get a JWT token.
2. Ensure at least one appointment exists in `InProgress` status.
3. `POST /appointments/{id}/medical-record` with:
   ```json
   {
     "veterinarianId": "00000000-0000-0000-0000-000000000000",
     "anamnesis": "Routine checkup",
     "diagnosis": "Healthy",
     "treatmentPlan": "No treatment needed"
   }
   ```
4. Observe HTTP 500 with `System.ArgumentException` stack trace — expected HTTP 400.

Identical reproduction applies to `POST /appointments/{id}/prescriptions` with `"veterinarianId": "00000000-0000-0000-0000-000000000000"` and a valid items array.

### Expected Behavior

HTTP 400 Bad Request with a validation error body such as:
```json
{ "errors": { "VeterinarianId": ["VeterinarianId must be a non-empty GUID."] } }
```

### Actual Behavior

HTTP 500 Internal Server Error with the full `System.ArgumentException` stack trace:
```
System.ArgumentException: VeterinarianId must be a non-empty GUID. (Parameter 'request')
   at VeterinaryClinic.Application.MedicalRecords.MedicalRecordService.CreateAsync(...)
   at VeterinaryClinic.API.Controllers.MedicalRecordController.Create(...)
   ...
```
Stack trace includes local file paths, leaking infrastructure details.

### Fix Guidance

Two options (can be combined):
1. **In the controllers** — add `catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }` to `MedicalRecordController.Create` and `PrescriptionController.Create`.
2. **In the DTOs** — add a custom `[ValidGuid]` data annotation to `Guid? VeterinarianId` in `CreateMedicalRecordRequest` and `CreatePrescriptionRequest` that rejects `Guid.Empty` at model-binding level (before the service is called). This is the cleaner approach as it centralises validation in the DTO layer where it belongs.
3. **Global exception middleware** — add a global exception handler that maps `ArgumentException` to HTTP 400, so this pattern is handled once for the whole API.

Artifacts: `context/qa-artifacts/20261223-004840/bug001b-guid-empty-response.png`.

### Verification Notes (2026-12-22)

Verified on git HEAD `6f998260106f30fa8657c572468cab51f4d95587` (working tree with fix applied to both controllers).

**VERIFIED FIXED.** Fix applied: `catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }` added to both `MedicalRecordController.Create` and `PrescriptionController.Create` (before the existing `KeyNotFoundException` catch block).

Verification results:

- `POST /appointments/{id}/medical-record` with `veterinarianId: "00000000-0000-0000-0000-000000000000"` → HTTP 400 `{"error":"VeterinarianId must be a non-empty GUID. (Parameter 'request')"}`
- `POST /appointments/{id}/prescriptions` with same `veterinarianId` and a valid items array → HTTP 400 `{"error":"VeterinarianId must be a non-empty GUID. (Parameter 'request')"}`

No HTTP 500 response. No stack trace leaked. The fix resolves the issue for both affected endpoints.

Screenshots:
- `context/qa-artifacts/20261222-120000/04-bug001b-medical-record-400.png` (Swagger UI response for medical-record endpoint)
- `context/qa-artifacts/20261222-120000/06-bug001b-prescription-400.png` (Swagger UI response for prescriptions endpoint)

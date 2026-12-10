# TASK: Veterinary Clinic Management System

## 1. Application Description
A web application to manage daily operations of a veterinary clinic, replacing paper records and spreadsheets. It centralizes pet owners, pets, medical histories, appointments, prescriptions, inventory/medications, and billing with a strict appointment lifecycle.

## 2. Main User Flows
- **Administrator / Receptionist:** Registers new owners and pets, schedules appointments, checks in pets upon arrival, processes payments, issues invoices, and handles exceptional state rollbacks.
- **Veterinarian:** Views assigned appointments, records anamnesis and diagnoses, adds performed services and consumed medications, issues prescriptions, and updates the pet's medical record.
- **Pet Owner:** Views linked pets, vaccination/medical history, and upcoming or past appointments.

## 3. Business Rules
- **Appointment State Machine:**
  - Main flow: `Appointment` -> `CheckIn` -> `InProgress` -> `Ready` -> `Paid` -> `Closed`.
  - Alternative states: `Cancelled` (allowed from any stage before `InProgress`, requires a cancellation reason) and `OnHold` / `WaitingForResults` (pause from `InProgress`).
  - Forward-only transitions along the main chain.
  - Rollbacks are restricted exclusively to the Administrator role and must record an entry in the Audit Log.
  - Transition to `Paid` is blocked if the pending balance is greater than zero.
  - `Closed` is a terminal state (no further edits or transitions).
- **Financials:** Appointment total is automatically calculated from attached line items (services + medications).
- **Data Integrity:** Soft-delete must be used for Owners and Pets so historical appointments and medical records are never lost.
- **Auditing:** Every status or amount change must record who made the change and when.

## 4. Technology Constraints
- **Backend:** C# / .NET 8 RESTful Web API.
- **Database:** PostgreSQL with Entity Framework Core (relational schema with indexes on owner phone, pet chip/tattoo number, and pet name).
- **Security:** JWT Authentication and Role-Based Access Control (RBAC: Admin, Veterinarian, PetOwner).
- **Architecture:** State machine transitions must be centralized in a dedicated service with explicit guard rules (no scattered `if/else` blocks in controllers).

## 5. Acceptance Criteria
- Invalid state transitions (e.g., skipping from `Appointment` directly to `Paid`, or cancelling an `InProgress` visit) return a validation error.
- Attempting to mark an appointment as `Paid` with an unpaid balance fails.
- Soft-deleted pets or owners disappear from active searches while remaining intact in historical appointment records.
- Non-admin users receive a `403 Forbidden` response when attempting a state rollback.

## 6. Out-of-Scope Features
- Frontend UI implementation (this phase covers the backend REST API and database schema only).
- Integration with external payment gateways (payments are recorded manually).
- Automated email/SMS reminders to pet owners.
- Binary file storage for X-rays/photos (store metadata/URLs only for MVP).
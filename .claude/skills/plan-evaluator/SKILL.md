---
name: plan-evaluator
description: Compares the generated implementation plan (context/PLAN.md) against requirements (TASK.md), records findings in context/PLAN_REVIEW.md, and assigns a readiness verdict.
---

# Plan Evaluator Skill

Follow these steps to audit the implementation plan against the specification:

1. **Read inputs:**
   - Read `TASK.md` from the repository root (requirements, business rules, tech constraints, acceptance criteria, and out-of-scope features).
   - Read `context/PLAN.md` and inspect the repository `.csproj` / folder structure.

2. **Evaluate the plan across 5 dimensions:**
   - **Requirements Coverage:** Are all user flows, business rules (state machine transitions, zero-balance guard, soft-delete, audit log), and acceptance criteria from `TASK.md` covered?
   - **Scope Discipline:** Are all items listed under `Out-of-Scope Features` excluded from the increments?
   - **Increment Ordering & Dependencies:** Are increments small, self-contained, and ordered without circular or missing dependencies?
   - **Technical Assumptions:** Do the runtime version (`.csproj`), database, and architecture match project standards?
   - **Testability:** Does every increment have clear, verifiable acceptance criteria?

3. **Write `context/PLAN_REVIEW.md`:**
   Save a structured review report to `context/PLAN_REVIEW.md` containing:
   - **Verdict:** Exactly one of `READY`, `READY WITH MINOR CHANGES`, or `REVISE BEFORE IMPLEMENTATION`.
   - **Summary:** Brief overall assessment.
   - **Findings & Issues:** Specific gaps, scope creep, or mismatches (with increment numbers).
   - **Recommended Changes:** Actionable edits if the verdict is not `READY`.

4. **Report back:** Output the verdict and a short summary of findings in the chat.
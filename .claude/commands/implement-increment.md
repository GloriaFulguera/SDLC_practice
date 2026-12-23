---
description: "Validate and implement a specific increment from context/PLAN.md using the implementation subagent."
argument-hint: "<increment-number>"
disable-model-invocation: true
---

Implement Increment **$ARGUMENTS** from `context/PLAN.md`.

Before invoking the subagent, perform these quick checks:
1. Validate that `$ARGUMENTS` is a valid increment number in `context/PLAN.md`.
2. Read `context/PLAN.md` and verify that Increment `$ARGUMENTS` currently has status `pending` and that every increment listed under its `Depends on` field has status `completed`.
3. If the increment is already `completed`, does not exist, or has uncompleted dependencies, report the exact reason to the user and **do not** invoke the implementation agent.

If all checks pass:
- Invoke the `implementation` subagent with the prompt: `"Implement Increment $ARGUMENTS from context/PLAN.md following all rules and acceptance criteria."`
- Once the subagent finishes, summarize the outcome and remind the user to review the `git diff` before running the next increment.
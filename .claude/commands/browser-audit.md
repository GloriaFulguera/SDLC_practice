---
description: "Run the Browser QA subagent against http://localhost:5220/swagger using Playwright MCP and record findings in context/QA_REPORT.md and context/BUGS.md."
argument-hint: "[optional-focus-or-bug-id]"
disable-model-invocation: true
---

Run a Browser QA audit against `http://localhost:5220/swagger`.

1. Check that the application is reachable at `http://localhost:5220/swagger` (if not, inform the user to run `dotnet run` first and stop).
2. Invoke the `qa` subagent with:
   - If `$ARGUMENTS` is empty: `"Audit the main user flows at http://localhost:5220/swagger using Playwright MCP and record results in context/QA_REPORT.md and context/BUGS.md."`
   - If `$ARGUMENTS` is provided: `"Verify or audit the following target at http://localhost:5220/swagger using Playwright MCP: $ARGUMENTS. Update context/QA_REPORT.md and context/BUGS.md."`
3. Summarize the passed flows, recorded bugs, NOT RUN items, and suggest the next step.
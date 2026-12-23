# Bug Fix Workflow

1. **Audit (`qa` via `/browser-audit`)**
   - Tests `http://localhost:5220/swagger` with Playwright MCP.
   - Records reproducible bugs in `context/BUGS.md` and run summary in `context/QA_REPORT.md`.
   - Does **not** edit source code.

2. **Fix (`implementation`)**
   - Reads the target bug entry in `context/BUGS.md` and relevant `.claude/rules/`.
   - Fixes the root cause, adds a regression test, runs `dotnet build && dotnet test`, and marks the bug `fixed` in `context/BUGS.md`.

3. **Verify (`qa` via `/browser-audit BUG-XXX`)**
   - Re-runs the exact reproduction steps in the browser.
   - Marks the bug `verified` in `context/BUGS.md` if it passes and logs the verification in `context/QA_REPORT.md`.
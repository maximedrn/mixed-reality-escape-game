# Tohannic Unity project instructions

This optional excerpt is for the repository root. Merge relevant rules into an existing AGENTS.md only after reviewing local instructions.

- Work on the user-authorized checkout. Confirm the branch, revision and user changes before editing. Never switch branches, reset work or touch a user's save to fix a test.
- For broad refactoring use `$tohannic-refactor` and read `.agents/GOAL.md`. For focused tasks open only the appropriate entries in `.agents/GUIDE.md`.
- Preserve GUIDs, .meta files, scene wiring, physical alignment, SQL history and French UI. Check implementation before treating design documentation as shipped behavior.
- Follow project CMake, analyzer, formatting and Unity test workflows. Protect meaningful contracts. Report device-only checks separately from host checks.
- Implement and validate scoped changes in small steps. Avoid unrelated migrations or speculative features. Respect the user's requested scope and permissions.

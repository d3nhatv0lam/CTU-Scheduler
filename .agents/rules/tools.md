---
description: "Multi-project build/test verification loop, RTK CLI proxy fallback, staging hygiene, and CodeGraph/XERJ navigation."
trigger: model_decision
---

# Tools, Code Search & Verification

## 1. Verification Loop (Definition of Done)
Strictly separate Build (compile/type safety) from Test (behavioral correctness). Report success only for steps actually executed in the session.

- **Code Changes (C# / AXAML)**:
  - Build modified project(s) via `rtk dotnet build --no-restore` (or `dotnet build --no-restore`). When modifying shared `CTUScheduler`, also build affected UI projects (`CTUScheduler.Desktop.UI`, `CTUScheduler.Mobile.UI`) or `"CTU Scheduler.slnx"` for cross-cutting contract changes.
  - Run affected tests via `rtk dotnet test tests/CTUScheduler.Tests/CTUScheduler.Tests.csproj`.
  - Leave zero new compiler warnings or errors.
- **Rules / Docs / Config Changes**: Validate YAML frontmatter, links, and consistency; skip `dotnet build`/`test` unless code or `.csproj`/`.slnx` files were touched.
- **Commit & Staging Hygiene**: Follow `AGENTS.md` two-mode commit policy (leave unstaged by default; commit atomically per sub-task only when permitted by user). Never stage generated/local outputs (`BenchmarkDotNet.Artifacts/`, `artifacts/`, `bin/`, `obj/`, `.codex/`, personal IDE/hook files).

## 2. RTK CLI Proxy (Optional)
- Prefix supported `git` and `dotnet` shell commands with `rtk` (`rtk git status`, `rtk git diff`, `rtk dotnet build ...`, `rtk dotnet test ...`) to compress CLI output.
- If `rtk` is unavailable or fails, fall back transparently to standard `git` / `dotnet` without interrupting the task.

## 3. Codebase Navigation & Fallbacks
- **CodeGraph**: Primary tool for call hierarchies, symbol graphs, and inter-layer dependencies (`codegraph_explore` MCP tool or `codegraph explore "<query>"`). Fall back to `read_file` and text search if `.codegraph/` or the CLI is absent.
- **XERJ**: Use for natural-language repo search (`xerj search --prefix ctu-scheduler "<query>"`), definitions (`xerj def "<symbol>" --prefix ctu-scheduler`), and reference corpora (`xerj code timetable-refs "<problem>"`). Cite `file:line`; fall back to standard search if unavailable.

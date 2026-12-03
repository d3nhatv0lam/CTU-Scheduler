# CTU Scheduler — Agent Core Guidelines

## 1. Project Overview & Identity
- **Repository**: CTU-Scheduler (Cross-platform client application for Can Tho University course scheduling, timetable generation, and academic tracking).
- **Core Stack**: .NET 10 · C# latest · Avalonia 12 · ReactiveUI · Microsoft.Extensions.DependencyInjection · Serilog.
- **Solution Layout** (`CTU Scheduler.slnx`): Shared project `CTUScheduler` (`Core`, `Infrastructure`, `AppServices`, shared `Presentation`), platform UI libraries (`CTUScheduler.Desktop.UI`, `CTUScheduler.Mobile.UI`), platform heads (`CTUScheduler.Desktop`, `CTUScheduler.Android`, `CTUScheduler.iOS`), `tests/CTUScheduler.Tests`, and `benchmarks/CTUScheduler.Benchmarks`.

## 2. Decision-Making & Behavioral Policy
- **Reuse-First (No Reinvention)**: Search existing helpers, extensions, converters, controls, and services in `CTUScheduler` plus standard .NET 10 / Avalonia / ReactiveUI APIs before creating new abstractions.
- **Autonomous Technical Decisions**: Choose standard, low-risk solutions matching repo patterns. Ask only on ambiguous requirements, major architectural tradeoffs, new dependencies, or breaking changes.
- **Scope Discipline**: Modify only task-related files. Never perform unrelated refactoring; note out-of-scope improvements at the end of the reply.
- **Evidence & Objectivity**: Verify claims via CodeGraph, XERJ, or file reads before stating facts. Always cite `file:line` or `Folder/File.cs`.

## 3. Git Branch & Atomic Commit Policy
- **Branching**:
  - Never edit or commit directly on `master`. If on `master` (or given a `{base}` branch), create `<type>/<kebab-case-intent>` (`feat/`, `fix/`, `refactor/`, `perf/`, `test/`, `docs/`, `chore/`) from `{base}` first.
  - On an active work branch (`feat/*`, `fix/*`), continue if the task shares its goal; if unrelated, ask briefly whether to branch from `master` or the current branch.
  - Use lowercase semantic names (never phase numbers like `p1`/`phase-2` or uppercase). Delete temporary `subagent-*` branches right after merging.
- **Two-Mode Commit Execution**:
  - **Default (Unauthorised to Auto-Commit)**: Never run `git commit` autonomously; leave changes in the working tree for user trace and suggest Conventional Commit message(s). When later asked to commit, split multi-concern working trees into separate **atomic commits** (`git add <files>`, never blind `git add .` / `-A`).
  - **Opt-In Auto-Commit (When Explicitly Permitted by User)**: Immediately create an **atomic commit** after each completed sub-task passes `build + test` (staging only that sub-task's files) before starting the next sub-task.
  - **Push**: Never run `git push` unless explicitly commanded.
- **Commit Format**: `<type>(<scope>): <imperative summary>` (`<= 72` chars; `scope` in `core|app|infra|presentation|desktop|mobile|android|ios|tests|ci|docs`; diff must 100% match summary).

## 4. Specialized Rules (`.agents/rules/`)
- [.agents/rules/architecture.md](.agents/rules/architecture.md): Multi-head Clean Architecture invariants, Core independence, DI, `OperationResult`, schedule preservation, and targeted doc sync.
- [.agents/rules/coding.md](.agents/rules/coding.md): Reuse-first rules, method/SRP design, C#/.editorconfig standards, xUnit testing, Serilog, and threading.
- [.agents/rules/tools.md](.agents/rules/tools.md): Multi-project verification loop, RTK fallback, artifact staging hygiene, and CodeGraph/XERJ navigation.
- [.agents/rules/planning.md](.agents/rules/planning.md): Two-tier planning, atomic sub-task decomposition, checkpoints, and state drift recovery.
- [.agents/rules/communication.md](.agents/rules/communication.md): Direct, anti-AI tone and natural language matching.

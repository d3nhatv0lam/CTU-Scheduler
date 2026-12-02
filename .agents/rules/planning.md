---
description: "Two-tier task planning, Implementation Plan Artifacts, atomic commit-sized sub-tasks, checkpoints, and state drift recovery in docs/plans/."
trigger: model_decision
---

# Task Planning & State Management

## 1. Two-Tier Planning Mechanism
- **Simple Tasks** (typos, renames, localized single-file fixes): Execute directly after a one-sentence intent note; never create plan files.
- **Tier 1 — Implementation Plan Artifact**: Required for multi-layer, multi-file, architectural, high-risk, or ambiguous tasks. Present for user review and approval before editing source files.
- **Tier 2 — Workspace Plan (`docs/plans/<YYYY-MM-DD-task-name>.md`)**: Required for long-running, multi-phase tasks spanning sessions. Serves as durable state tracking across context boundaries.

## 2. Atomic Sub-Task Decomposition
- Decompose every complex plan into **atomic, commit-sized sub-tasks**. Each sub-task must represent one cohesive, independently buildable and testable change (never lump multi-feature waves of dozens of files into a single step).
- Standard `docs/plans/` sections: (1) Objective & acceptance criteria, (2) Architectural decisions, (3) Ordered atomic sub-tasks with target files, (4) Risks & open questions, (5) Build/test verification commands, (6) Live progress checklist.

## 3. Checkpoints & State Drift Recovery
- **Sub-Task Checkpoints**: Run required build/tests upon finishing **each atomic sub-task**. If the user authorized auto-commit, create that sub-task's atomic commit (`git add <subtask-files>`) immediately before starting the next sub-task; otherwise update progress cleanly for user trace.
- **Resuming Across Sessions**: Always re-read the active `docs/plans/` file and inspect current code/`git status`/`git log`—never rely on chat memory alone.
- **Missing Plan or State Drift**: If no plan exists when asked to resume, inspect git history/code and report known vs. unknown state before acting. If source code contradicts the plan checklist, stop, reconcile via `git diff` + build/test, and update the plan to match ground reality first.

---
description: "Reuse-first policy, method/SRP design, C# implementation practices, xUnit testing, Serilog logging, and threading guidelines."
trigger: glob
globs: "**/CTUScheduler*/**/*.cs, **/CTUScheduler*/**/*.axaml, **/tests/**/*.cs, **/benchmarks/**/*.cs"
---

# Coding Conventions & Quality Guidelines

> [!IMPORTANT]
> **Scope**: Handwritten source code only. Ignore generated files (`*.g.cs`, `*.AssemblyInfo.cs`), build outputs (`bin/**`, `obj/**`, `artifacts/**`), and third-party assets.

## 1. Reuse-First (No Reinventing the Wheel)
- **Search Before Create**: Before adding a `Helper`, `Extension`, `Converter`, `Behavior`, `Control`, or `Service`, search `Core/Extensions`, `Core/Helpers`, `AppServices/Helpers`, `Presentation/Shared` (via CodeGraph/search) and prefer built-in .NET 10 BCL, Avalonia, and ReactiveUI APIs.
- **Shared Over Duplicated**: Never copy-paste converters, formatters, or UI logic between `CTUScheduler.Desktop.UI` and `CTUScheduler.Mobile.UI`. Place reusable cross-platform logic in `CTUScheduler` under the proper layer.
- **Justified New Code**: Introduce new custom utilities only when required by layer boundaries, OS-specific APIs, or measured performance needs.

## 2. Method & Function Design
- **SRP & Side Effects**: One clear responsibility and one abstraction level per method. Query methods (`Get*`, `Find*`, `Is*`, `Can*`, `Calculate*`) must never mutate state.
- **Size & Complexity**: Target `<= 35` lines and `<= 3–4` parameters (group cohesive inputs into a `readonly record struct` or options object). Use guard clauses (`return` early) to keep nesting `<= 2–3` levels; decompose long render/parse/mapping methods into named private step helpers.
- **Naming & Async Signatures**: Use specific `PascalCase` `VerbNoun` names (`BuildConflictMatrix`, `TryParseSemesterRow`; avoid vague `Process`, `Handle`, `DoWork`). Append `Async` to Task-returning methods (unless framework signatures forbid) and take `CancellationToken cancellationToken = default` last on cancellable I/O or CPU work.
- **No Silent Stubs**: Never return fake no-ops (`Task.CompletedTask`, `false`, `null`) for unimplemented interface methods; implement properly or throw `NotSupportedException`.

## 3. C# Implementation Standards
- **Formatting**: `.editorconfig` is the single source of truth (`file_scoped` namespaces, `I*` interfaces, `_camelCase` private fields, `var` preferences, unused `using` removal).
- **Types & Collections**: Prefer `record` for immutable models/DTOs/snapshots (`class` for mutable state). Expose `IReadOnlyList<T>` by default (`IList<T>`/`ISet<T>` only when mutation/uniqueness is part of the contract). Follow C# 13 `ref struct` rules for `Span<T>`/`ReadOnlySpan<T>` (never cross `await`/`yield`).
- **Async & Null Safety**: Use `ConfigureAwait(false)` in non-UI layers (`Core`, `Infrastructure`, `AppServices`) where context capture is unnecessary. Never use `.Result`/`.Wait()` or `async void` (except documented UI event handlers). Avoid `!` without an explanatory comment.

## 4. Unit Testing
- **Stack & Naming**: `xUnit` + `FluentAssertions` + `NSubstitute`; name tests `MethodName_StateUnderTest_ExpectedBehavior` with blank-line-separated Arrange / Act / Assert blocks.
- **Scope & Isolation**: Cover scheduling algorithms, business rules, validators, state machines, converters, edge cases, and bug-fix regressions (skip trivial DTO getters/setters). Zero external side effects (no real network or disk writes).

## 5. Logging, Threading & Comments
- **Serilog**: Inject `ILogger<T>` via constructor. Use static templates with named properties (`_logger.LogInformation("Loaded {CourseCount} courses for {SemesterId}", count, semesterId)`); never interpolate (`$""`) inside log templates.
- **Threading & Disposal**: Run CPU-bound solving/scoring on `Task.Run()`; keep async I/O (`HttpClient`, file/PDF) pure `async/await`. Dispatch Rx to UI via `.ObserveOn(RxApp.MainThreadScheduler)` (or `Dispatcher.UIThread` outside Rx). Dispose `Bitmap` and transient resources promptly.
- **Comments**: Document *why* (constraints, workarounds, magic numbers), not *what*. Tag deliberate shortcuts with `// ponytail: <rationale>`. Add XML docs (`///`) only where public contracts are non-obvious.

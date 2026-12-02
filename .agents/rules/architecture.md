---
description: "Multi-head Clean Architecture invariants, Core independence, ReactiveUI MVVM, DI lifetimes, OperationResult, schedule preservation, and targeted doc sync."
trigger: model_decision
---

# Architecture & Structural Constraints

## 1. Architectural Invariants (Strictly Enforced)
Adjust only with explicit architectural rationale and user approval.

- **Dependency Direction**: `Heads (Desktop / Android / iOS) → Platform UI (Desktop.UI / Mobile.UI) → Shared Presentation → AppServices → Core ← Infrastructure`. Enforced across both `.csproj` references (`CTU Scheduler.slnx`) and namespaces (`CTUScheduler.<Layer>.<Area>`).
- **Core Independence**: `Core` contains domain logic, models, algorithms, and interfaces only. Never reference Avalonia, ReactiveUI, concrete Infrastructure (HTTP, PDF, Excel), or DI containers.
- **Cross-Platform Presentation**: Shared `Presentation` inside `CTUScheduler` must stay OS-agnostic; keep Windows/Velopack/Android/iOS-specific packages and controls inside `Desktop.UI`, `Mobile.UI`, or the respective head project.
- **Dependency Injection**: Constructor injection is mandatory. Strictly forbid Service Locator (`App.Current.Services` or static resolvers).
- **Scheduling Logic Preservation**: Protect `Core/Models/Academic/`, `IScheduleScorer`, and `ScheduleValidator`. Never touch on unrelated tasks; bug fixes require minimal scope + regression tests; refactors must preserve 100% behavior; scoring/algorithm changes require explicit user requirements + empirical verification.

## 2. Project Conventions
- **Composition Roots**: Each platform head (`CTUScheduler.Desktop`, `CTUScheduler.Android`, `CTUScheduler.iOS`) acts as its platform's Composition Root and wires DI via layer extensions (`AddAppServices()`, `AddInfrastructure()`, `AddSharedPresentation()`, `AddDesktopUi()` / `AddMobileUi()`).
- **DI Lifetimes**: `Singleton` for stores (`PlannedCourseStore`, `TuitionFeeStore`, `CtuSessionStore`, `TeachingPlanStore`) and `AppState`; `Transient` for stateless Use Cases and ViewModels; `IHttpClientFactory` manages HTTP clients/handlers; `Scoped` where isolated worker/session scopes justify it.
- **Navigation**: Route through `INavigationRegionManager` (and `IBackNavigationCoordinator` for system/hardware back); do not call `Router.Navigate` directly unless modifying navigation infrastructure.
- **Error Handling**: Use `OperationResult` (`Core/Models/Shared/Results/`) for expected domain failures (schedule conflicts, full classes, invalid inputs). Reserve specific Exceptions for unrecoverable technical/IO faults; never use empty `catch {}` or swallow exceptions silently.
- **ReactiveUI & MVVM**: Inherit `ViewModelBase` or `SessionSyncViewModelBase`, use `[Reactive]` / `[ObservableAsProperty]`, keep Views free of business logic, never reference Avalonia `Control` types in ViewModels, and dispose lifecycle-tied Rx subscriptions via `.DisposeWith(_disposables)`.

## 3. Targeted Documentation Sync (Structural Changes Only)
- **Trigger Gate**: Check documentation **only** when modifying `.slnx` projects, layer boundaries, DI/Navigation/`OperationResult` contracts, build/run commands, design tokens, or supported platforms. Skip completely on routine features and bug fixes.
- **Targeted Sync Map** (read only affected sections, never scan all docs):
  - `.slnx`, layers, DI, Navigation, build commands → `.agents/rules/architecture.md`, `CONTRIBUTING.md` (*Quy tắc kiến trúc* / *Bắt đầu nhanh*), `README.md` (*Kiến trúc* / *Cài đặt*).
  - Theme tokens, surfaces, layout primitives → `DESIGN.md`.
  - Platform support or product positioning → `PRODUCT.md`.
  - `AGENTS.md` impact → propose updates and obtain maintainer approval before editing; never modify `LICENSE` or `TERMS.md` without explicit consent.

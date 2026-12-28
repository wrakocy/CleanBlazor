# AGENTS.md

Wrak.CleanBlazor is a Blazor Server application (.NET 11) — a starting point for a new
Clean Architecture solution, with no business domain of its own yet. `Core` (CQRS use cases via
MediatR, models, validators) is depended on by `Infrastructure` (repositories and/or external API
clients) and `Web` (the Blazor Server UI, wired together with dependency injection). See
[.docs/](.docs/) for the full architecture write-up.

> Working in Visual Studio with GitHub Copilot instead of Claude Code? This same guidance is
> mirrored in [.github/copilot-instructions.md](.github/copilot-instructions.md) and
> [.github/instructions/](.github/instructions/) — keep both in sync if you edit either side.

## Persistence model

Not yet chosen — decided per domain, not globally. Options: external API client(s)
(`I<System>Client` declared in Core) and/or EF Core (`I<Entity>Repository` declared in Core),
both implemented in `Infrastructure`. Replace this section with the chosen option(s).

## Build & Test

```bash
dotnet format Wrak.CleanBlazor.slnx
dotnet restore Wrak.CleanBlazor.slnx
pwsh ./Verify-Package-Versions.ps1
dotnet build Wrak.CleanBlazor.slnx
dotnet test Wrak.CleanBlazor.slnx
```

While iterating, scope `dotnet test` to one project/class. CI (`.github/workflows/ci.yml`) runs
this same ladder; see the README "Branching, CI and Deployment" section for CI/deploy details.
Deploy never builds, and no secrets or `#{token}#` placeholders belong in any `appsettings*.json`.

## Project Map

| Path | Purpose |
| --- | --- |
| `Wrak.CleanBlazor.Core` | Use cases (Commands/Queries/Handlers), domain events, models, validators, interfaces. No dependency on Infrastructure or Web. |
| `Wrak.CleanBlazor.Infrastructure` | Implementations of Core interfaces: repositories and/or external API clients, `AppBus`, cross-cutting filters. |
| `Wrak.CleanBlazor.Web` | The ASP.NET Core host and Blazor Server UI (MudBlazor). All DI wiring lives in `Extensions/DependencyInjectionExtensions.cs`, called from `Program.cs`. |
| `Wrak.CleanBlazor.UnitTests` | xUnit/Moq tests for Core, Infrastructure, and Web, mirroring their namespaces, plus shared test-data `Builders/`. |
| `Wrak.CleanBlazor.IntegrationTests` / `Wrak.CleanBlazor.FunctionalTests` | Integration tests (real dependencies) and full-stack functional tests (`WebApplicationFactory`). |

Task skills live in [.claude/skills/](.claude/skills/) (`add-cqrs-feature`, `add-blazor-page`,
`add-unit-test`, `verify-and-review`, etc.) — use the one matching the task.

## Load-Bearing Conventions

### MUST
- Core MUST NOT reference Infrastructure or Web.
- All use-case dispatch MUST go through `IAppBus`; only `AppBus` (in Infrastructure) may inject
  `IMediator` directly.
- Every command/query request class MUST null-guard its constructor args via `Throw`
  (`.ThrowIfNull().Value`); it MUST NOT contain business-rule validation.
- Every handler MUST guard its injected dependencies in the constructor, and its request (and
  required members) at the top of `Handle`.
- A command handler that changes state MUST publish a domain event via `_appBus.Publish(...)`
  after the underlying write succeeds, if anything else in the app caches or reacts to that state.
- Business-rule validation MUST live in a `ValidatorBase<TModel>` colocated with its model — never
  inline in a handler or a Blazor component.
- All cross-cutting DI registration MUST happen in the one `DependencyInjectionExtensions.cs`,
  called in explicit order from `Program.cs`.
- Any service shared across Blazor circuits (e.g. an in-memory cache) MUST be registered
  `Singleton`; anything session/user-scoped MUST be `Scoped`.
- Generated client/DTO code MUST NOT be hand-edited — regenerate it and fix the hand-written call
  sites instead.
- A Blazor component MUST fetch/send data only via `_appBus` — never a repository, an API client,
  or `IMediator` directly.

### SHOULD
- One folder per use case under `Core/<Domain>/Features/<UseCase>/`, containing exactly the
  request + handler for that use case.
- One test class per method under test (`<Class>_<Method>.cs`), not one file per class.
- Test models SHOULD be built via `Builders/<Domain>/<Model>Builder.cs` with a `.WithRandomData()`
  convenience method once a model has any structure.
- Functional tests SHOULD assert only route success + visible page text, not internal state or
  interactivity.
- New shared validation rules SHOULD be added as `ValidationExtensions` methods (create the
  class if it doesn't exist yet) before writing a new inline `.Must(...)` that might duplicate one.
- The in-memory cache-service pattern (`CacheServiceBase<TSnapshot>`, not included in the
  template) SHOULD only be introduced for a domain backed by an external API — not for a
  DB-backed domain reading through a repository.

### MUST NOT
- MUST NOT inject `IMediator` outside `AppBus`.
- MUST NOT put DTO/wire-shape or EF-entity concerns into a handler's public signature — convert
  to/from them only immediately around the boundary call.
- MUST NOT create a second, parallel unit-test project "just in case" — one `UnitTests` project
  only, mirroring source namespaces.
- MUST NOT name a functional test class after its containing folder when it doesn't match the page
  it tests — name it after the page.

### Code comments
- Write no comment unless it explains a non-obvious *why* (hidden constraint, workaround,
  surprising behavior). Never restate the code; prefer one short inline `//`.
- MUST NOT add `<summary>`/XML doc tags. Don't add comments to code you didn't otherwise change.

## PR Workflow

One primary agent implements, writes/updates its own tests, and runs the deterministic
[Build & Test](#build--test) ladder. Specialist reviewers (`code-reviewer`, `test-reviewer`,
`security-reviewer`) are independent checks invoked only when the change touches their risk
boundary — see the agent descriptions and
[verify-and-review](.claude/skills/verify-and-review/SKILL.md) for when and how to brief each.
Review your own `git diff` first; reviewers report findings and edit nothing. Re-run only the
checks a fix affects.

**Never `git commit`, `git push`, or create/update a pull request without the user's explicit,
in-the-moment confirmation of that specific action.** Implementing, testing, and reviewing never
implies permission. State what you're about to commit/push and to which branch/remote, and wait
for a clear yes — separately for commit, push, and PR, never implied by an earlier approval. This
applies to every agent in this repo, primary and specialist alike.

# Copilot Instructions

<!-- This describes the Wrak.CleanBlazor template itself. If you generated a new solution
     from it via `dotnet new blazor-clean -n <Company>.<Product>`, update the name/description
     below (and AGENTS.md to match) and fill in the persistence-model section once decided. -->

Wrak.CleanBlazor is a Blazor Server application (.NET 11) — a starting point for a new
Clean Architecture solution, with no business domain of its own yet. `Core` (CQRS use cases via
MediatR, models, validators) is depended on by `Infrastructure` (repositories and/or external API
clients) and `Web` (the Blazor Server UI, wired together with dependency injection). See `.docs/`
for the full architecture write-up.

> Working in Claude Code instead of Visual Studio? This same guidance is mirrored in
> [AGENTS.md](../AGENTS.md) and [.claude/skills/](../.claude/skills/) — keep both in sync if you
> edit either side.

## Persistence model

Not yet chosen — decided per domain, not globally. Options: external API client(s)
(`I<System>Client` declared in Core) and/or EF Core (`I<Entity>Repository` declared in Core),
both implemented in `Infrastructure`. Replace this section with the chosen option(s).

## Build & Test

Primary workflow is Visual Studio: open `Wrak.CleanBlazor.slnx` and hit F6 — `Web` is
already the default startup project and every launch profile runs with
`ASPNETCORE_ENVIRONMENT=Development` — then run tests from Test Explorer (xUnit + Moq).

From the CLI, the full verification ladder:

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

Per-task guidance lives in `.github/instructions/*.instructions.md` and applies automatically
based on the files being edited (`add-*` for building features and tests, `code-review-*` for
GitHub Copilot Code Review; the Security file applies only at an auth/secrets/input-handling
boundary).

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

## Development & Review Workflow

One primary pass implements, writes/updates its own tests, and runs the Build & Test ladder above.
The `.github/agents/*.agent.md` reviewers (`code-reviewer`, `test-reviewer`, `security-reviewer`)
are independent checks invoked only when a change touches their risk boundary — each file says
when to invoke and when to skip. Review your own diff first; reviewers report findings and edit
nothing. Re-run only the checks a fix affects.

**Never `git commit`, `git push`, or create/update a pull request without the user's explicit,
in-the-moment confirmation of that specific action.** Implementing, testing, and reviewing never
implies permission. State what you're about to commit/push and to which branch/remote, and wait
for a clear yes — separately for commit, push, and PR, never implied by an earlier approval. This
applies to every agent in this repo, primary and specialist alike.

## Enabling this file

Custom instructions are off by default in Visual Studio. Enable them under **Tools → Options →
GitHub → Copilot → Copilot Chat → "Enable custom instructions to be loaded from
.github/copilot-instructions.md files and added to requests."**

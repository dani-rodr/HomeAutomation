# CLAUDE.md

Agent reference for the HomeAutomation repository — a **NetDaemon V7** (.NET 11 / C# 14) home automation app running on Home Assistant.

- [NetDaemon docs](https://netdaemon.xyz/) · [GitHub](https://github.com/net-daemon/netdaemon)
- **Coding standards & naming conventions →** [CODING_GUIDELINES.md](./CODING_GUIDELINES.md)

---

## Golden-Path Commands

```bash
dotnet build                        # Build
dotnet test                         # Run all tests
nd-codegen                          # Regenerate HA entities → HomeAssistantGenerated.cs
dotnet csharpier format .           # Format (CSharpier)
dotnet csharpier check .            # Check formatting
dotnet format <project> --verify-no-changes   # Verify analyzer / editorconfig issues
.\publish.ps1                       # Deploy to Home Assistant add-on
dotnet test --settings ./build/coverlet.runsettings --collect:"XPlat Code Coverage"   # Coverage workflow
```

> Coverage scope: only `src/apps/**` (automation logic). 40 % staged baseline threshold.

---

## Architecture (TL;DR)

```
/apps
  /Area          ← Room automations (Bathroom, Bedroom, Kitchen, …)
  /Common
    /Base        ← AutomationBase → MotionAutomationBase, FanAutomationBase
    /Contracts   ← Shared records: MotionLight, MotionFan, TrackedPerson
    /Interface   ← IAutomation
    /Services    ← DimmingLightController, HaEventHandler (composition)
  /Security      ← Locks, location, notifications
  /Helpers       ← Constants (HaIdentity, HaEntityStates), TimeRange
```

### Entity Mapping

Each area has one `XxxEntities` class beside its app. It is the only place that names that area's Home Assistant entities.

```
Area/Pantry/PantryEntities.cs        # one per room
Area/Pantry/Devices/MotionSensor.cs  # Devices/ holds single physical devices only
Security/SecurityEntities.cs
Common/GlobalEntities.cs             # whole-house entities used by more than one area
```

- Automations take the area's `XxxEntities` directly. No per-automation interface or mapper class.
- Group entities that belong together with the shared records `MotionLight` and `MotionFan`.
- Map each entity once, in the area that owns it. Another area injects the owner's class and exposes only what it needs, e.g. `public MotionLight Bathroom => bathroom.Light;`.
- `XxxEntities` holds the room's `MotionSensor`. It also runs automations, so only that room's app may start it; an area reading another room's entities must not.
- Dependencies go one way: Pantry → Bathroom, LivingRoom → Kitchen and Pantry, Desk → LivingRoom, Security → rooms. If two areas need each other, move the shared entity to `GlobalEntities`.
- Remove an entity when no automation reads it.
- Tests build the real class with `HaContext.CreateEntities<PantryEntities>()`. Entity IDs are checked in `ServiceCollectionExtensionsTests`.

### Composition over Inheritance

Complex behaviours (dimming, event handling) live in **service classes** injected via composition, not extra base classes.

- `DimmingLightController` replaces the old `DimmingMotionAutomationBase`.
- `HaEventHandler` wraps `IHaContext.Events`.

### Automation Lifecycle

1. Constructor (DI only — **never block**)
2. `StartAutomation()` → calls `GetSwitchableAutomations()`
3. Master switch toggles subscriptions on/off
4. `Dispose()` → cleans up via `CompositeDisposable`

---

## Critical Rules

### 1. Subscription Memory Safety

Every Rx subscription **must** be returned from `GetSwitchableAutomations()` (or explicitly tracked and disposed). Untracked subscriptions = **memory leaks**.

```csharp
// ✅ Correct — tracked by base class
protected override IEnumerable<IDisposable> GetSwitchableAutomations()
{
    yield return sensor.StateChanges().Subscribe(HandleChange);
}

// ❌ Wrong — never disposed
public override void StartAutomation()
{
    sensor.StateChanges().Subscribe(HandleChange);
}
```

### 2. Error Handling in Subscriptions

An unhandled exception inside `Subscribe()` **terminates the stream**. Always use `SubscribeSafe()` or a try-catch wrapper.

```csharp
// ✅ 
sensor.StateChanges()
    .SubscribeSafe(OnStateChanged, ex =>
        Logger.LogError(ex, "Subscription error in {Class}", nameof(MyAutomation)));

// ❌ 
sensor.StateChanges().Subscribe(OnStateChanged); // one throw = dead stream
```

### 3. No Raw Async Lambdas in Subscribe

Wrap with try-catch + CancellationToken; never fire-and-forget async inside `Subscribe()`.

---

## Key Helpers & Extensions

| Helper / Extension | Purpose |
|---|---|
| `IsOn()` / `IsOff()` | Filter state changes |
| `IsOnForSeconds(n)` / `IsOnForMinutes(n)` | Time-delayed state filter |
| `WhenStateIsFor(pred, ts)` | Generic time-based filter |
| `BinarySensorEntity.IsOccupied()` | Occupancy check |
| `HaIdentity.IsManuallyOperated(userId)` | Manual vs system action |
| `TimeRange.IsCurrentTimeInBetween(h1, h2)` | Hour-range check |

---

## Quick Collection Patterns

| When | Use |
|---|---|
| Fixed small list of entities | `[] ` collection expression |
| Combining sources | `[..a, ..b]` spread |
| Subscriptions / complex logic | `yield return` |
| Complex conditionals | tuple `switch` expression |

---

## Project Config Notes

- **Versions**: .NET, NetDaemon and add-on slug live in `Directory.Build.props`; keep `nd-codegen` in `.config/dotnet-tools.json` on the same version
- **Area settings**: `apps/Area/*/Config/*.settings.yaml` is the only source of default values and is embedded in the app; settings classes hold no values. The live files on Home Assistant hold only the settings that differ from the defaults and are never touched by a deploy. Saving settings restarts that area's app
- **Motion sensors**: the ESPHome firmware (`esphome/Common/ld2410.base.yaml` in `HomeAssistant-Configuration`) owns detection, hold time, recovery and the nightly restart; this repo only sets the delay and follows presence. `MotionSensorContractTests` fails when an entity the code uses is missing from `HomeAssistantGenerated.cs`, so after changing the firmware, flash, run `nd-codegen`, then test
- **Generated code**: `HomeAssistantGenerated.cs` (run `nd-codegen` to refresh)
- **Global usings**: `apps/GlobalUsings.cs` — add when ≥ 3 files share a namespace
- **EditorConfig**: `.editorconfig` enforces style rules
- **Final newline preference**: keep `insert_final_newline = true`
- **HA connection**: `appsettings.json` → `homeassistant.local:8123`
- **Dev token**: `appsettings.Development.json`

---

## Formatting & Diagnostics Preferences

- **Primary formatter**: use `dotnet csharpier format .` for broad formatting changes.
- **Verification**: use `dotnet csharpier check .` and `dotnet format <project> --verify-no-changes` to confirm formatter / analyzer cleanliness.
- **Targeted fixes first**: if only imports or whitespace are failing, prefer `dotnet format --diagnostics IMPORTS WHITESPACE --include ...` over repo-wide churn.
- **EditorConfig first**: if `dotnet format` suddenly reports many `FINALNEWLINE` diagnostics, inspect `.editorconfig` before mass-editing files.
- **VSCode diagnostics**: if CLI build/test/format checks are clean but VSCode still shows problems, reload the C# language server or window before changing code.
- **Transient compiler locks**: `CS2012` / `VBCSCompiler` file-lock errors can happen when build/test overlap; rerun sequentially before treating them as code issues.

# LogFly

LogFly lets you choose how much each part of your game writes to the Unity Console. If you're debugging enemy AI, you can log every target change and still see only warnings and errors from the save system. You can change both settings while the game is running in the Editor.

```csharp
EnemyLog.Verbose("Lost sight of the player");
SaveLog.Warning("Save file missing. Loading the backup.");
```

By default, release builds keep only LogFly errors and exceptions. Unity removes the other calls and the code that builds their messages. Your existing `Debug.Log` calls stay as they are.

## Installation

LogFly supports Unity 6000.0 to 6000.7. You need Git installed.

In Unity's Package Manager, select **+ > Install package from git URL** and paste:

```text
https://github.com/tarragonfly/LogFly.git?path=Packages/logfly#0.2.0
```

If your scripts use an `.asmdef` file, add `LogFly` to **Assembly Definition References**. Scripts in `Assembly-CSharp` can use it right away.

<details>
<summary>Manual installation and tested Unity versions</summary>

Add this entry to `dependencies` in `Packages/manifest.json`:

```json
"logfly": "https://github.com/tarragonfly/LogFly.git?path=Packages/logfly#0.2.0"
```

Unity installs `com.unity.modules.imgui` 1.0.0 from LogFly's package manifest.

The EditMode tests and Windows Mono builds (development and release) passed on 6000.0.85f2, 6000.6.12f1 and 6000.7.1f1. Windows IL2CPP builds were also tested on 6000.0.85f2.

</details>

## Your first Console message

Create `EnemyLog.cs`:

```csharp
using LogFly;

[LogArea("Enemy AI")]
public static partial class EnemyLog
{
}
```

An **area** is a group of messages you control together. LogFly adds the logging methods to the empty class when Unity compiles your scripts. You can use `EnemyLog` from any enemy script.

Add these lines to `Start()` in a `MonoBehaviour` on an active GameObject:

```csharp
EnemyLog.Info("Started patrol", this);
EnemyLog.Verbose($"Starting position: {transform.position}", this);
```

Press Play. At the default level, `Info`, you'll see one message:

```text
[Enemy AI] Started patrol
```

Open **Window > Analysis > LogFly** and set **Enemy AI** to **Verbose**. The next time `Start()` runs, you'll see the starting position too.

Click either entry to highlight the object you passed as `this`. Double-click the entry to open the line in your script.

### Links to objects in closed scenes

If you close the scene, Unity can no longer highlight `this`. To find the object again later, include a link in the message. For example, in an enemy spawner with `using LogFly;`:

```csharp
EnemyLog.Warning($"{ConsoleLink.To(this)} has no enemy prefab", this);
```

Select the Console entry, then click the link in the details below the list. LogFly opens the scene if needed and selects the spawner's GameObject.

**Opening a closed scene replaces the open scenes.** Unity prompts you to save modified scenes first. Choose **Cancel** to keep them open. LogFly won't open a scene in Play Mode.

<details>
<summary>Links in Play Mode, assets and unsaved scenes</summary>

| Object | Link behavior |
|---|---|
| Asset or object saved in a scene | Works across Edit Mode and Play Mode. A component link selects its GameObject. |
| Object spawned in Play Mode | Works until the object is destroyed or Play Mode ends |
| Object in an unsaved scene, in Prefab Mode or in `DontDestroyOnLoad` | Name only. Pass the object as context. |
| Null or destroyed object | `null` |

The Console shows the reason if a link fails. Call `ConsoleLink.To` on the main thread. It also works with `Debug.Log`. Players get only the object's name. In the Editor, `Editor.log`, `Application.logMessageReceived` and `LogAssert.Expect` receive the rich text tags too.

</details>

## Log levels

Under **Levels in this Editor**, choose the least important message you want to see for each area. Changes apply immediately to new messages.

| Level | Messages you'll see |
|---|---|
| `Verbose` | All messages |
| `Info` | Info, warnings, errors and exceptions |
| `Warning` | Warnings, errors and exceptions |
| `Error` | Errors and exceptions |
| `Off` | None |

Unity saves these settings locally for your user and project. **Reset to default levels** resets all areas. Your teammates and builds use the defaults in your scripts unless they change them.

For example, to start the save system at `Warning`, create `SaveLog.cs`:

```csharp
using LogFly;

[LogArea(DefaultLevel = LogLevel.Warning)]
public static partial class SaveLog
{
}
```

If you leave out the area name, LogFly uses the class name without the trailing `Log`. `SaveLog` appears as **Save**.

<details>
<summary>Changing levels from a debug menu or script</summary>

With `using LogFly;` in your script, set the area's `Level`:

```csharp
EnemyLog.Level = LogLevel.Verbose;
```

The Editor restores your previous settings when you exit Play Mode. In a build, the new level lasts until you change it or restart the game. You can only turn on messages the build includes.

Use `LogAreas.All` to list registered areas or `LogAreas.TryFind(name, out LogArea area)` to find one by name. The Editor window lists all areas. In a build, each area registers the first time you use its class.

</details>

## Release builds

By default, a release build includes `Error` and `Exception` calls from every area. To keep more detail for a bug report, open **Window > Analysis > LogFly** and find **Release builds**.

1. Set **Every area keeps** to **Warnings and errors** to include warnings across the game.
2. Under **Keep every call**, select **Enemy AI** to include `Info` and `Verbose` calls for enemies too.
3. Click **Apply** to recompile, then **File > Save Project** to save the settings for the active build target.

**The area's level still applies.** To see enemy positions in this build, set `EnemyLog.Level = LogLevel.Verbose;` in game code before logging, or set `DefaultLevel` to `LogLevel.Verbose` on the class. Changing **Levels in this Editor** only affects the Editor.

**Keep gameplay code outside log calls.** If you write `SaveLog.Info(SaveGame())` and the build removes the call, `SaveGame()` never runs. Save first, then log the result.

### Development builds

The Editor includes every log call. To include every call in a build:

| Unity version | Build settings |
|---|---|
| 6000.0 to 6000.5 | Enable **Development Build**. |
| 6000.6 and newer | Enable **Development Build** and **Script Debugging**, or set **Player Settings > Other Settings > Managed Code Variant** to **Instrumented**, **Checked** or **Debug**. |

On 6000.6 and newer, **Development Build** alone uses the release rules when **Managed Code Variant** is **Release**. The variant also affects release builds. Set it back to **Release** before shipping.

When a build starts, look for `[LogFly]` in the Console to see which calls it includes.

<details>
<summary>Build profiles and scripting define symbols</summary>

The window edits **Player Settings > Scripting Define Symbols** for the active target. **Revert** discards pending edits. The active build profile's symbols are read-only here. If the profile has its own Player Settings, edit them in the profile.

| Symbols | Calls kept in a release build |
|---|---|
| None | Errors and exceptions in all areas |
| `LOG_WARNINGS` | Warnings, errors and exceptions in all areas |
| `LOG_NO_ERRORS` | None |
| `LOG_NO_ERRORS` and `LOG_WARNINGS` | Warnings only |
| `LOG_AREA_ENEMY_AI` | All calls in Enemy AI, plus errors and exceptions elsewhere |
| `LOG_NO_ERRORS` and `LOG_AREA_ENEMY_AI` | All calls in Enemy AI only |

Each `LOG_AREA_<NAME>` keeps every call in that area regardless of the other symbols. LogFly converts the name to uppercase and replaces each character outside `A-Z` and `0-9` with `_`. `Save System` and `Save_System` share a symbol. The window warns about shared symbols.

Symbols are case-sensitive. The window and build summary report unknown `LOG_AREA_` symbols. Other typos, such as `LOG_WARNING`, have no effect and produce no warning.

Set symbols project-wide in Player Settings, the build profile's **Scripting Defines** or `BuildPlayerOptions.extraScriptingDefines`. The build summary reads all three. Avoid `csc.rsp`: its symbols can differ between assemblies and don't appear in the summary. The calling assembly decides which conditional calls to include. The assembly declaring the area controls `LOG_NO_ERRORS` and `IsEnabled`.

From 6000.6 onward, LogFly uses `UNITY_INCLUDE_INSTRUMENTATION`. On 6000.6.12f1 and 6000.7.1f1, **Development Build** alone didn't define it with the Release variant.

</details>

## Moving from Debug.Log

You can switch one system at a time. LogFly uses `Debug.unityLogger`, so Unity's log filters, stack trace settings and `Application.logMessageReceived` still apply. LogFly doesn't add a separate log file, an in-game console or structured logging.

| Unity | LogFly |
|---|---|
| `Debug.Log`, `print` | `SaveLog.Info(message)` |
| `Debug.Log` behind a debug flag | `SaveLog.Verbose(message)` |
| `Debug.LogWarning` | `SaveLog.Warning(message)` |
| `Debug.LogError` | `SaveLog.Error(message)` |
| `Debug.LogException` | `SaveLog.Exception(exception)` |

Each method takes an optional `UnityEngine.Object` as its second argument. `Exception` logs the original exception without an area prefix. The other methods take a string. Use `ToString()` for objects or an interpolated string in place of `Debug.LogFormat` and its warning and error variants.

Keep using `Debug.Assert` for assertions. LogFly doesn't change Unity's own messages or uncaught exceptions.

## Reference

<details>
<summary>Performance and expensive messages</summary>

When a build removes a call, it also removes the work to build the message. When you silence an area at runtime, C# still evaluates the arguments. Use `IsEnabled` before formatting expensive messages, especially in `Update()`:

```csharp
if (EnemyLog.IsEnabled(LogLevel.Verbose))
{
    EnemyLog.Verbose($"{name} is at {transform.position}", this);
}
```

`IsEnabled` returns false if the build excludes the call or the area's level filters it out. A filtered constant string allocates no managed memory. For messages it writes, LogFly creates a second string with the area prefix.

Time per call on one PC, measured in Windows release Players on Unity 6000.0.85f2:

| Call | IL2CPP | Mono |
|---|---|---|
| Removed from build | 0 ns | 0 ns |
| Filtered, constant string | 2 ns | 2.5 ns |
| Filtered, interpolated string | 190 ns | 200 ns |
| Filtered before formatting with `IsEnabled` | 1.2 ns | 0.6 ns |
| Written to the log | 31 µs | 2.4 µs |
| Written with **Stack Trace > Log** set to **None** | 2.5 µs | 2.5 µs |

In these runs, IL2CPP wrote a stack trace for every message. Mono wrote one only for exceptions. You can change this per log type in **Player Settings > Stack Trace**. IL2CPP release stack traces can omit the calling method, including for direct `Debug.Log` calls.

</details>

<details>
<summary>Area names, compiler errors and custom logging methods</summary>

LogFly's Roslyn source generator adds `Verbose`, `Info`, `Warning`, `Error`, `Exception`, `IsEnabled`, `Level` and `Area` to your class. `EnemyLog.Area` exposes `Name`, `ReleaseSymbol`, `DefaultLevel` and `Level`.

- `LOGFLY001`: Use a top-level, non-generic `static partial` class. It can be public or internal.
- `LOGFLY002`: Include at least one letter from A to Z or a digit in the area name.
- `CS0579`: Put `[LogArea]` on only one part of the class.
- `CS0542`: Choose a class name different from any generated member.
- `CS0111`: Remove any method with the same name and parameters as a generated method.
- `CS1618`: Use a lambda such as `message => SaveLog.Info(message)` when assigning a conditional method to a delegate. This applies to `Verbose`, `Info` and `Warning`, plus `Error` and `Exception` with `LOG_NO_ERRORS`.

Classes with the same area name share a level. The first class to register sets the default. The window warns if the defaults differ.

Call generated methods directly. Your own `Info(string message)` overload takes calls without a context object and stays in release builds. A wrapper also keeps the work to build its arguments. If you use a wrapper, add `[HideInCallstack]` to let the Console open the caller's line.

</details>

<details>
<summary>Using LogFly in a Unity package</summary>

Add `LogFly` to your package assembly's `.asmdef` references. Declare areas in that assembly and give them names unique to the package. They appear in the project's LogFly window and follow the project's build settings.

Unity doesn't support Git URLs in `package.json` dependencies. Install LogFly in each project's `Packages/manifest.json`.

</details>

<details>
<summary>Reporting direct Debug.Log calls with TF1029</summary>

If you use [Tarragon.Fly() Unity Analyzers](https://github.com/tarragonfly/com.tarragonfly.analyzers), add this line to `Assets/Settings.TarragonFly.Analyzers.additionalfile`:

```text
discouraged_members = UnityEngine.Debug.Log -> Info on a log area, UnityEngine.Debug.LogFormat -> Info on a log area, UnityEngine.MonoBehaviour.print -> Info on a log area, UnityEngine.Debug.LogWarning -> Warning on a log area, UnityEngine.Debug.LogWarningFormat -> Warning on a log area, UnityEngine.Debug.LogError -> Error on a log area, UnityEngine.Debug.LogErrorFormat -> Error on a log area, UnityEngine.Debug.LogException -> Exception on a log area
```

</details>

<details>
<summary>Building and testing LogFly</summary>

The repository is a Unity 6000.0 project with the package embedded in `Packages/logfly`. The generator in `Packages/logfly/Source~` requires the .NET 8 SDK. Run its tests from the repository root:

```powershell
dotnet test Packages/logfly/Source~/LogFly.Generator.sln
```

Build the generator in Release and copy the DLL to `Packages/logfly/Runtime` if its contents changed:

```powershell
& Packages/logfly/Tools~/Build.ps1
```

Run the EditMode tests in Unity's Test Runner. After Unity compiles the project, run the analyzers from the repository root:

```powershell
& (Get-Item Library/PackageCache/com.tarragonfly.analyzers@*/Tools~/Analyze.ps1).FullName -Assembly 'LogFly*' -IncludePackages -FailOnFindings
```

If you don't use the analyzers, the Inspector shows `TarragonFly.Analyzers.Scope` as a missing reference in the package's `.asmdef` files. It has no effect in those projects.

</details>

## License

MIT. See [LICENSE](LICENSE).

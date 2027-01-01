# LogFly

LogFly is a Unity logging package with one static logger class for each area of a game, such as saving, audio or enemy AI. A Roslyn source generator writes the log methods of each class from a `[LogArea]` attribute. The methods are `[Conditional]`: the compiler removes the calls a release build doesn't keep, together with their arguments.

- Each area has its own level, which you can change in the Editor and from code.
- Release builds keep `Error` and `Exception` calls by default. Scripting define symbols change which calls are compiled in.
- An Editor window sets the levels and the release symbols.
- Console entries open at the line of your log call.
- A message can contain links to objects. A click opens the object's scene and selects the object.

## Limits

LogFly writes through `Debug.unityLogger`. It has no file output, in-game console or structured logging, and it doesn't remove or redirect `Debug.Log` calls.

Log calls:

- A log method takes a `string`. Where `Debug.Log` takes an object, pass `ToString()` or an interpolated string.
- `Verbose`, `Info` and `Warning` can't be assigned to a delegate (CS1618). With `LOG_NO_ERRORS` defined, `Error` and `Exception` can't be either. Assign a lambda that calls the method.

Area classes:

- A class named `Area`, `Level`, `IsEnabled`, `Verbose`, `Info`, `Warning`, `Error` or `Exception` collides with the generated member of that name (CS0542).
- A method you declare in an area class with the name and parameters of a generated method is a compile error (CS0111).
- A method with the same name and other parameters compiles, and release builds don't remove it. An `Info(string message)` you declare takes every `Info` call that passes no context object.
- `[LogArea]` belongs on one part of a partial class. On two parts it's a duplicate attribute (CS0579).

Area names and symbols:

- Areas with the same name share one level. The default level of the class that registers first applies.
- Names that give the same release symbol, such as `Save System` and `Save_System`, are kept or removed together.
- A name needs at least one letter from A to Z or one digit (`LOGFLY002`).
- Define symbols are case-sensitive. A misspelled or lowercase symbol has no effect. The window and the build summary report a `LOG_AREA_` symbol that matches no area, but not other misspellings, such as `LOG_WARNING`.

## Requirements

- Unity 6000.0 to 6000.7. The EditMode tests pass on 6000.0.85f2, 6000.6.12f1 and 6000.7.1f1. Release builds and development builds are tested with Windows Mono Players on the same three versions, and with Windows IL2CPP Players on 6000.0.85f2.
- `com.unity.modules.imgui` 1.0.0, resolved from the package manifest.
- Git, to install from the repository URL.

## Installation

Add this line to the `dependencies` of `Packages/manifest.json`:

```json
"logfly": "https://github.com/tarragonfly/LogFly.git?path=Packages/logfly#0.2.0"
```

Scripts in `Assembly-CSharp` can use LogFly right away. In an assembly with an `.asmdef` file, add `LogFly` to its Assembly Definition References.

## Declaring an area

Declare a `static partial` class with `[LogArea]`:

```csharp
using LogFly;

[LogArea]
public static partial class SaveLog
{
}

[LogArea("Enemy AI", DefaultLevel = LogLevel.Warning)]
public static partial class EnemyLog
{
}
```

The area name is the argument of the attribute. Without one, it's the class name without a trailing `Log`: `SaveLog` gives `Save`, and a class named `Log` gives `Log`. `DefaultLevel` is `Info` if you don't set it.

The class can be public or internal, in a namespace or in the global namespace. A class that isn't `static partial`, is nested in another type or is generic is reported as `LOGFLY001`.

The generator adds these members:

| Member | Contents |
|---|---|
| `Verbose`, `Info`, `Warning`, `Error`, `Exception` | The log methods |
| `IsEnabled(LogLevel level)` | Whether a call at that level is compiled in and at or above the area's level |
| `Level` | The area's level, which you can set |
| `Area` | The `LogArea` object, with `Name`, `ReleaseSymbol`, `DefaultLevel` and `Level` |

## Writing log calls

```csharp
using System.IO;
using UnityEngine;

public class SaveFile : MonoBehaviour
{
    public string Load(string path)
    {
        if (!File.Exists(path))
        {
            SaveLog.Warning($"No save file at {path}", this);
            return null;
        }

        SaveLog.Verbose($"{new FileInfo(path).Length} bytes on disk");
        try
        {
            string json = File.ReadAllText(path);
            if (json.Length == 0)
            {
                SaveLog.Error("The save file is empty", this);
                return null;
            }

            SaveLog.Info($"Loaded {path}");
            return json;
        }
        catch (IOException exception)
        {
            SaveLog.Exception(exception, this);
            return null;
        }
    }
}
```

| Method | Console entry |
|---|---|
| `Verbose(string message, Object context = null)` | Log |
| `Info(string message, Object context = null)` | Log |
| `Warning(string message, Object context = null)` | Warning |
| `Error(string message, Object context = null)` | Error |
| `Exception(Exception exception, Object context = null)` | Exception |

Messages are written as `[Save] message`. `Exception` writes the exception as `Debug.LogException` does, without the `[Save]` prefix.

The optional `context` argument is the `UnityEngine.Object` the message is about. LogFly passes it to Unity's logger, and the Console highlights the object when you click the entry.

A call that isn't compiled in doesn't evaluate its arguments. Keep code the game depends on out of them.

### Links to objects

The Console highlights a `context` object only while it's loaded. A `ConsoleLink.To` link in the message still works after the object's scene is closed:

```csharp
using LogFly;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private GameObject _enemyPrefab;

    private void OnValidate()
    {
        if (_enemyPrefab == null)
        {
            EnemyLog.Warning($"{ConsoleLink.To(this)} has no enemy prefab", this);
        }
    }
}
```

Select the entry in the Console, then click the link in the details below the list. LogFly selects the GameObject or asset and highlights it in the Hierarchy or the Project window. A component's link selects its GameObject.

A closed scene is opened first and replaces the scenes you have open. Unity asks whether to save modified scenes before that, and **Cancel** keeps them open. LogFly doesn't open scenes in Play Mode. When a link can't be opened, the Console window shows the reason.

| Object | Link |
|---|---|
| Asset, or object in a saved scene | Works in Edit Mode and in Play Mode, whichever mode wrote it |
| Object spawned in Play Mode | Works until the object is destroyed or Play Mode ends |
| Object in an unsaved scene, in Prefab Mode or in `DontDestroyOnLoad` | No link, only the object's name. Pass the object as `context` |
| Null or destroyed object | No link, only the text `null` |

Players get only the object's name. Editor messages contain the link's rich text tags, and `Editor.log`, `Application.logMessageReceived` and `LogAssert.Expect` get them too.

`ConsoleLink.To` also works in a `Debug.Log` message. Call it on the main thread.

### IsEnabled

A compiled-in call below the area's level writes nothing, but its arguments are still evaluated. Put work that is only done for a message behind `IsEnabled`:

```csharp
using System.Linq;
using LogFly;
using UnityEngine;

public class EnemyPositionLogger : MonoBehaviour
{
    [SerializeField] private Transform[] _enemies;

    private void Update()
    {
        if (EnemyLog.IsEnabled(LogLevel.Verbose))
        {
            string positions = string.Join(", ", _enemies.Select(enemy => $"{enemy.name} {enemy.position}"));
            EnemyLog.Verbose($"Enemies: {positions}", this);
        }
    }
}
```

`IsEnabled` returns false for a level that isn't compiled in.

## Levels and the LogFly window

The levels are `Verbose`, `Info`, `Warning`, `Error` and `Off`. An area writes messages at its level and above, and `Off` writes nothing. Exceptions are written at every level except `Off`.

### In the Editor

**Window > Analysis > LogFly** lists every area with its default level and its level in this Editor. All `[LogArea]` classes are listed, including classes that haven't logged anything.

- A change applies at once, in Edit Mode and in Play Mode.
- Levels are saved per user and project in `EditorUserSettings`, outside version control.
- **Reset to default levels** removes every saved level.

The window warns about an area that several classes declare with different default levels, and about areas that share a release symbol.

Levels set in the window apply to the Editor only. In a Player, every area starts at its default level.

### From code

Set `Level` for a debug menu or a command line argument:

```csharp
using System;
using System.Linq;
using LogFly;
using UnityEngine;

public static class CommandLineLogLevels
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Apply()
    {
        if (Environment.GetCommandLineArgs().Contains("-verboseEnemies"))
        {
            EnemyLog.Level = LogLevel.Verbose;
        }
    }
}
```

In the Editor, a level set by game code during Play Mode is reset when Play Mode ends. A Player doesn't reset levels.

`LogAreas.All` lists the registered areas, and `LogAreas.TryFind(name, out LogArea area)` finds one by name. In a Player, an area registers when its class is first used.

## Release builds

The Editor compiles every log call. The Unity version decides which Player builds do:

| Unity version | Builds that compile every log call |
|---|---|
| 6000.0 to 6000.5 | Builds with **Development Build** |
| 6000.6 and newer | Builds with the **Managed Code Variant** Instrumented, Checked or Debug, and development builds with **Script Debugging** |

**Managed Code Variant** is in **Player Settings > Other Settings**. Its default is Release, which adds no log calls. From 6000.6 on, LogFly uses the `UNITY_INCLUDE_INSTRUMENTATION` symbol of the variant, and `DEVELOPMENT_BUILD` has no effect.

On 6000.6 and newer, a development build with the variant Release and without **Script Debugging** keeps the same calls as a release build. Unity's manual says that **Development Build** still defines `UNITY_INCLUDE_INSTRUMENTATION`, but it doesn't in 6000.6.12f1 and 6000.7.1f1. For development builds that have to keep every log call, enable **Script Debugging**, or set the variant to Instrumented, Checked or Debug. The variant applies to release builds as well: set it back to Release before you make one.

All other builds compile these calls:

| Define symbols | Calls kept in a release build |
|---|---|
| none | `Error` and `Exception` of every area |
| `LOG_WARNINGS` | `Warning`, `Error` and `Exception` of every area |
| `LOG_AREA_<NAME>` | Every call of that area, and `Error` and `Exception` of the other areas |
| `LOG_NO_ERRORS` | None |
| `LOG_NO_ERRORS` and `LOG_WARNINGS` | `Warning` of every area |
| `LOG_NO_ERRORS` and `LOG_AREA_<NAME>` | Every call of that area |

`<NAME>` is the area name in upper case, with every character outside `A-Z` and `0-9` replaced by `_`. The symbol of `Enemy AI` is `LOG_AREA_ENEMY_AI`.

The area's level still applies to a call that is compiled in. An area at level `Info` writes no `Verbose` message, with or without its `LOG_AREA_` symbol.

Define the symbols for the whole project: in **Player Settings > Scripting Define Symbols**, in the **Scripting Defines** of a build profile or in `BuildPlayerOptions.extraScriptingDefines`. Don't define them in `csc.rsp` files, which don't apply to every assembly: a log call is compiled according to the symbols of the assembly that makes it, while `LOG_NO_ERRORS` and `IsEnabled` use the symbols of the assembly that declares the area.

### Release builds without symbols

A release build with no LogFly symbol keeps the `Error` and `Exception` calls of every area, package areas included, and no other log call. LogFly has no effect on `Debug.Log` calls, Unity's own messages or uncaught exceptions.

### The release section of the window

The **Release builds** section of the LogFly window edits the symbols in the Player Settings of the active build target.

- **Every area keeps**: `Nothing`, `Errors`, `Warnings and errors` or `Warnings, no errors`.
- **Keep every call**: one toggle for each area, shown with its symbol. A `LOG_AREA_` symbol that matches no area is listed as unknown.
- **Apply** writes the pending changes and recompiles the scripts. **Revert** discards them. **File > Save Project** saves Player Settings to disk.

Symbols of the active build profile are listed read-only. When that profile has its own Player Settings, the whole section is read-only.

### Build summary

Every Player build writes one line to the Console before it starts:

```
[LogFly] Release build for Standalone: every area keeps errors. Areas that keep every call: Save. Symbols that match no area: LOG_AREA_SAVES.
[LogFly] Development build for Standalone: every log call is compiled in.
[LogFly] Release build for Standalone with Managed Code Variant Checked: every log call is compiled in.
[LogFly] Development build for Standalone with Managed Code Variant Release: every area keeps errors. Areas that keep every call: none.
```

The line reads the Player Settings symbols of the build target, the symbols of the active build profile, `BuildPlayerOptions.extraScriptingDefines` and, from Unity 6000.6 on, the Managed Code Variant. It doesn't include symbols from `csc.rsp` files.

## Cost of a call

| Configuration | Cost |
|---|---|
| Release build, call not kept | None. The call and its arguments aren't compiled |
| Release build, `Error` or `Exception` call kept | None until the line runs. Then the cost of a compiled-in call |
| Compiled in, area level above the level of the call | The arguments, such as an interpolated string, and a level comparison |
| The same behind `IsEnabled` | A level comparison |
| Compiled in and written | The arguments, a second string with the `[Area]` prefix, and Unity's logging |

A call with a constant message below the area's level allocates no managed memory. LogFly has no interpolated string handlers, which require C# 10.

Times for one call in Windows release Players on 6000.0.85f2, measured on one PC:

| Call | IL2CPP | Mono |
|---|---|---|
| Not kept | 0 ns | 0 ns |
| Compiled in, area level above the level of the call, constant message | 2 ns | 2.5 ns |
| The same with an interpolated message | 190 ns | 200 ns |
| The same behind `IsEnabled` | 1.2 ns | 0.6 ns |
| Written | 31 µs | 2.4 µs |
| Written, stack trace of the `Log` type set to None | 2.5 µs | 2.5 µs |

The IL2CPP Player wrote a stack trace under every message, and the Mono Player wrote one only for exceptions. **Player Settings > Stack Trace** sets the stack trace for each log type. If an area's `Info` calls stay in an IL2CPP release build, set the `Log` type to None.

## Console and stack traces

Double-click a Console entry to open the line of your log call. The LogFly methods between your call and Unity's logger have `[HideInCallstack]`, and the stack trace lists them without a file link. If you wrap a log method in a method of your own, add `[HideInCallstack]` to the wrapper.

In an IL2CPP release Player, a stack trace can lack the method that made the log call. Direct `Debug.Log` calls lose the same frame.

`Debug.unityLogger.logEnabled`, `Debug.unityLogger.filterLogType`, `Application.logMessageReceived` and the Player's stack trace settings apply to LogFly messages as they do to `Debug.Log`.

## Areas declared by a package

A package declares its areas in its own assembly, with `LogFly` referenced in its `.asmdef`:

```json
{
    "name": "Example.Inventory",
    "references": [
        "LogFly"
    ]
}
```

```csharp
using LogFly;

namespace Example.Inventory
{
    [LogArea("Inventory", DefaultLevel = LogLevel.Warning)]
    public static partial class InventoryLog
    {
    }
}
```

Unity doesn't support Git URLs in the dependencies of a `package.json`. Add LogFly to the `manifest.json` of each project that uses the package.

The areas of a package are listed in the project's LogFly window, and the project's symbols decide which of their calls a release build keeps. Area names are shared by the whole project: give a package's areas names that a game is unlikely to use.

## Moving a project from Debug.Log

| Current call | LogFly call |
|---|---|
| `Debug.Log`, `print` | `Info` |
| `Debug.Log` behind a verbose flag | `Verbose`, without the flag |
| `Debug.LogWarning` | `Warning` |
| `Debug.LogError` | `Error` |
| `Debug.LogException` | `Exception` |
| `Debug.LogFormat`, `Debug.LogWarningFormat`, `Debug.LogErrorFormat` | `Info`, `Warning` or `Error` with an interpolated string |

LogFly has no replacement for `Debug.Assert`.

These differences change what a release build does:

- `Info` and `Warning` calls are removed by default, while `Debug.Log` and `Debug.LogWarning` calls are kept. Define `LOG_WARNINGS` or the area's symbol for the messages your bug reports need.
- The arguments of a removed call aren't evaluated. Move method calls with side effects out of them.
- A wrapper method of your own isn't removed, and its callers still build its arguments. Call the area class directly.

With [Tarragon.Fly() Unity Analyzers](https://github.com/tarragonfly/com.tarragonfly.analyzers), TF1029 reports new direct calls. Add this line to `Assets/Settings.TarragonFly.Analyzers.additionalfile`:

```
discouraged_members = UnityEngine.Debug.Log -> Info on a log area, UnityEngine.Debug.LogFormat -> Info on a log area, UnityEngine.MonoBehaviour.print -> Info on a log area, UnityEngine.Debug.LogWarning -> Warning on a log area, UnityEngine.Debug.LogWarningFormat -> Warning on a log area, UnityEngine.Debug.LogError -> Error on a log area, UnityEngine.Debug.LogErrorFormat -> Error on a log area, UnityEngine.Debug.LogException -> Exception on a log area
```

## Building and testing the generator

The package is in `Packages/logfly`. The rest of the repository is a Unity 6000.0 project with the package embedded. The generator's .NET solution is in `Packages/logfly/Source~` and needs the .NET 8 SDK.

Build the generator and run its tests from the repository root:

```powershell
dotnet test Packages/logfly/Source~/LogFly.Generator.sln
```

`Build.ps1` builds the generator in Release and copies the DLL into `Packages/logfly/Runtime` if its bytes changed:

```powershell
& Packages/logfly/Tools~/Build.ps1
```

Run the EditMode tests from the Unity Test Runner.

`Analyze.ps1` of [Tarragon.Fly() Unity Analyzers](https://github.com/tarragonfly/com.tarragonfly.analyzers) lists the findings in the package's code. Run it from the repository root after Unity has compiled the project:

```powershell
& (Get-Item Library/PackageCache/com.tarragonfly.analyzers@*/Tools~/Analyze.ps1).FullName -Assembly 'LogFly*' -IncludePackages -FailOnFindings
```

The `TarragonFly.Analyzers.Scope` reference in the package's `.asmdef` files is for the analyzers and does nothing in a project without them, where the Inspector of those files shows it as a missing reference.

## License

MIT. See [LICENSE](LICENSE).

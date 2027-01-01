# Changelog

## 0.2.0 - 2027-01-01

- `ConsoleLink.To` writes a link to a GameObject, component or asset into a log message. Clicking it in the Console selects the object, and opens its scene first if it's closed. Players get only the object's name.

## 0.1.0 - 2027-01-01

- `[LogArea]` source generator: `Verbose`, `Info`, `Warning`, `Error` and `Exception` methods, `IsEnabled`, `Level` and `Area` for each area class, with diagnostics `LOGFLY001` and `LOGFLY002`.
- A runtime level for each area, and `LogAreas` to list and find the registered areas.
- Release builds keep `Error` and `Exception` calls by default. `LOG_WARNINGS`, `LOG_AREA_<NAME>` and `LOG_NO_ERRORS` change which calls are compiled in.
- Development builds keep every call on Unity 6000.0 to 6000.5. On 6000.6 and newer, the Managed Code Variant decides: Instrumented, Checked and Debug keep every call, as do development builds with Script Debugging.
- Generated code and the package compile without the `DEVELOPMENT_BUILD` and static field warnings of Unity 6000.6 and 6000.7.
- Console entries open at the line of the log call.
- LogFly window in **Window > Analysis > LogFly**: levels for each user and project, and the release symbols of the active build target.
- One Console line before every Player build that reports what the build keeps.

# LogFly

One static logger class for each area of a game, written by a source generator from a `[LogArea]` attribute. Release builds keep `Error` and `Exception` calls by default, and scripting define symbols change which calls are compiled in. Levels and release symbols are set in **Window > Analysis > LogFly**.

Installation, log calls, release symbols, build behavior and the known limits are in the repository README: https://github.com/tarragonfly/LogFly

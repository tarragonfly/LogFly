using Microsoft.CodeAnalysis;

namespace LogFly.Generator
{
    internal static class Descriptors
    {
        public static readonly DiagnosticDescriptor UnsupportedClass = new DiagnosticDescriptor(
            "LOGFLY001",
            "Unsupported [LogArea] class",
            "'{0}' must be a static partial class that is not nested in another type and not generic, otherwise LogFly can't add the log methods",
            "LogFly",
            DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        public static readonly DiagnosticDescriptor UnusableAreaName = new DiagnosticDescriptor(
            "LOGFLY002",
            "Unusable log area name",
            "The log area name '{0}' needs at least one letter from A to Z or one digit, because its release symbol is made from them",
            "LogFly",
            DiagnosticSeverity.Error,
            isEnabledByDefault: true);
    }
}

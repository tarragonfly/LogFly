using System;
using System.Collections.Generic;
using System.Linq;

namespace LogFly.Editor
{
    internal static class ReleaseDefines
    {
        public const string WarningsSymbol = "LOG_WARNINGS";
        public const string NoErrorsSymbol = "LOG_NO_ERRORS";
        private const string AreaSymbolPrefix = "LOG_AREA_";

        public static string[] LogFlySymbols(IEnumerable<string> defines)
        {
            return defines.Where(IsLogFlySymbol).ToArray();
        }

        public static string[] AreaSymbols(IEnumerable<string> defines)
        {
            return defines.Where(IsAreaSymbol).Distinct().ToArray();
        }

        public static string[] UnknownAreaSymbols(IEnumerable<string> defines, IEnumerable<LogArea> areas)
        {
            return AreaSymbols(defines).Except(areas.Select(area => area.ReleaseSymbol)).ToArray();
        }

        public static EveryAreaKeeps KeptByEveryArea(IReadOnlyCollection<string> defines)
        {
            bool keepsWarnings = defines.Contains(WarningsSymbol);
            if (defines.Contains(NoErrorsSymbol))
            {
                return keepsWarnings ? EveryAreaKeeps.WarningsWithoutErrors : EveryAreaKeeps.Nothing;
            }

            return keepsWarnings ? EveryAreaKeeps.WarningsAndErrors : EveryAreaKeeps.Errors;
        }

        public static string DescribeKeptByEveryArea(IReadOnlyCollection<string> defines)
        {
            return KeptByEveryArea(defines) switch
            {
                EveryAreaKeeps.Nothing => "nothing",
                EveryAreaKeeps.Errors => "errors",
                EveryAreaKeeps.WarningsAndErrors => "warnings and errors",
                _ => "warnings and no errors"
            };
        }

        public static bool ProfileChangesKeptByEveryArea(IReadOnlyCollection<string> defines, IEnumerable<string> profileDefines, out string keptWithProfile)
        {
            keptWithProfile = DescribeKeptByEveryArea(defines.Concat(profileDefines).ToArray());
            return keptWithProfile != DescribeKeptByEveryArea(defines);
        }

        public static string[] WithChoices(IReadOnlyCollection<string> defines, EveryAreaKeeps everyAreaKeeps, IEnumerable<string> keptAreaSymbols)
        {
            List<string> chosenSymbols = new List<string>();
            if (everyAreaKeeps == EveryAreaKeeps.WarningsAndErrors || everyAreaKeeps == EveryAreaKeeps.WarningsWithoutErrors)
            {
                chosenSymbols.Add(WarningsSymbol);
            }

            if (everyAreaKeeps == EveryAreaKeeps.Nothing || everyAreaKeeps == EveryAreaKeeps.WarningsWithoutErrors)
            {
                chosenSymbols.Add(NoErrorsSymbol);
            }

            chosenSymbols.AddRange(keptAreaSymbols.Distinct().OrderBy(symbol => symbol, StringComparer.Ordinal));
            return defines
                .Where(define => !IsLogFlySymbol(define) || chosenSymbols.Contains(define))
                .Concat(chosenSymbols.Where(symbol => !defines.Contains(symbol)))
                .ToArray();
        }

        private static bool IsLogFlySymbol(string define)
        {
            return define == WarningsSymbol || define == NoErrorsSymbol || IsAreaSymbol(define);
        }

        private static bool IsAreaSymbol(string define)
        {
            return define.StartsWith(AreaSymbolPrefix, StringComparison.Ordinal);
        }
    }
}

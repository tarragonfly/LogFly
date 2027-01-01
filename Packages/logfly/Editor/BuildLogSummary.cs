using System;
using System.Collections.Generic;
using System.Linq;
#if UNITY_6000_6_OR_NEWER
using Unity.Scripting.LifecycleManagement;
#endif
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LogFly.Editor
{
    internal sealed class BuildLogSummary : BuildPlayerProcessor, IPreprocessBuildWithReport
    {
        private const string ReleaseVariant = "Release";
        private const string InstrumentationSymbol = "UNITY_INCLUDE_INSTRUMENTATION";

#if UNITY_6000_6_OR_NEWER
        [NoAutoStaticsCleanup]
#endif
        private static string[] s_extraScriptingDefines = Array.Empty<string>();

        public override void PrepareForBuild(BuildPlayerContext buildPlayerContext)
        {
#pragma warning disable TF7002 // Unity calls PrepareForBuild and OnPreprocessBuild on two instances of this class, and every Player build sets the value again.
            s_extraScriptingDefines = buildPlayerContext.BuildPlayerOptions.extraScriptingDefines ?? Array.Empty<string>();
#pragma warning restore TF7002
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            BuildSummary build = report.summary;
            NamedBuildTarget target = ActiveBuildSettings.TargetFor(build.platformGroup, build.GetSubtarget<StandaloneBuildSubtarget>());
            Debug.Log(LineFor(build.options, target.TargetName, ActiveBuildSettings.ManagedCodeVariantFor(target), DefinesFor(target), LogAreas.All));
        }

        internal static string[] DefinesFor(NamedBuildTarget target)
        {
            PlayerSettings.GetScriptingDefineSymbols(target, out string[] playerSettingsDefines);
            return playerSettingsDefines.Concat(ActiveBuildSettings.ProfileDefines).Concat(s_extraScriptingDefines).ToArray();
        }

        internal static string LineFor(BuildOptions options, string targetName, string managedCodeVariant, IReadOnlyCollection<string> defines, IReadOnlyList<LogArea> areas)
        {
            bool isDevelopmentBuild = (options & BuildOptions.Development) != 0;
            bool hasScriptDebugging = (options & BuildOptions.AllowDebugging) != 0;
            bool hasReleaseVariant = managedCodeVariant == ReleaseVariant;
            bool definesInstrumentation = defines.Contains(InstrumentationSymbol);
            string build = $"{(isDevelopmentBuild ? "Development" : "Release")} build for {targetName}";
            if (hasReleaseVariant && hasScriptDebugging)
            {
                build += " with Script Debugging";
            }
            else if (hasReleaseVariant && definesInstrumentation)
            {
                build += $" with {InstrumentationSymbol} defined";
            }
            else if (managedCodeVariant != null && (isDevelopmentBuild || !hasReleaseVariant))
            {
                build += $" with Managed Code Variant {managedCodeVariant}";
            }

            bool keepsEveryCall = managedCodeVariant == null
                ? isDevelopmentBuild
                : hasScriptDebugging || definesInstrumentation || !hasReleaseVariant;
            if (keepsEveryCall)
            {
                return $"[LogFly] {build}: every log call is compiled in.";
            }

            string[] keptAreas = areas
                .Where(area => defines.Contains(area.ReleaseSymbol))
                .Select(area => area.Name)
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            string keptAreaNames = keptAreas.Length > 0 ? string.Join(", ", keptAreas) : "none";
            string line = $"[LogFly] {build}: every area keeps {ReleaseDefines.DescribeKeptByEveryArea(defines)}. Areas that keep every call: {keptAreaNames}.";

            string[] unknownSymbols = ReleaseDefines.UnknownAreaSymbols(defines, areas);
            return unknownSymbols.Length > 0 ? $"{line} Symbols that match no area: {string.Join(", ", unknownSymbols)}." : line;
        }
    }
}

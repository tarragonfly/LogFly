using System;
using System.Reflection;
using LogFly.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;

namespace LogFly.Tests
{
    public class BuildLogSummaryTests
    {
        private static LogArea[] AudioAndSaveAreas()
        {
            return new[]
            {
                LogAreas.Register("Summary Test Save", "LOG_AREA_SUMMARY_TEST_SAVE", LogLevel.Info),
                LogAreas.Register("Summary Test Audio", "LOG_AREA_SUMMARY_TEST_AUDIO", LogLevel.Info)
            };
        }

        private static BuildPlayerContext ContextFor(string[] extraScriptingDefines)
        {
            BuildPlayerOptions options = new BuildPlayerOptions { extraScriptingDefines = extraScriptingDefines };
            return (BuildPlayerContext)Activator.CreateInstance(
                typeof(BuildPlayerContext), BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { options }, null);
        }

        [TestCase(BuildOptions.Development, null,
            "[LogFly] Development build for Standalone: every log call is compiled in.")]
        [TestCase(BuildOptions.Development | BuildOptions.AllowDebugging, null,
            "[LogFly] Development build for Standalone: every log call is compiled in.")]
        [TestCase(BuildOptions.None, "Checked",
            "[LogFly] Release build for Standalone with Managed Code Variant Checked: every log call is compiled in.")]
        [TestCase(BuildOptions.Development, "Instrumented",
            "[LogFly] Development build for Standalone with Managed Code Variant Instrumented: every log call is compiled in.")]
        [TestCase(BuildOptions.Development | BuildOptions.AllowDebugging, "Release",
            "[LogFly] Development build for Standalone with Script Debugging: every log call is compiled in.")]
        [TestCase(BuildOptions.Development, "Release",
            "[LogFly] Development build for Standalone with Managed Code Variant Release: every area keeps nothing. Areas that keep every call: none.")]
        [TestCase(BuildOptions.None, "Release",
            "[LogFly] Release build for Standalone: every area keeps nothing. Areas that keep every call: none.")]
        public void BuildOptionsAndManagedCodeVariantDecideWhetherEveryCallIsKept(BuildOptions options, string managedCodeVariant, string expected)
        {
            string line = BuildLogSummary.LineFor(options, "Standalone", managedCodeVariant, new[] { "LOG_NO_ERRORS" }, AudioAndSaveAreas());

            Assert.That(line, Is.EqualTo(expected));
        }

        [TestCase("ODIN_INSPECTOR",
            "[LogFly] Release build for Standalone: every area keeps errors. Areas that keep every call: none.")]
        [TestCase("LOG_WARNINGS;LOG_AREA_SUMMARY_TEST_SAVE;LOG_AREA_SUMMARY_TEST_AUDIO",
            "[LogFly] Release build for Standalone: every area keeps warnings and errors. Areas that keep every call: Summary Test Audio, Summary Test Save.")]
        [TestCase("LOG_NO_ERRORS;LOG_AREA_SUMMARY_TEST_SAVE;LOG_AREA_RENAMED",
            "[LogFly] Release build for Standalone: every area keeps nothing. Areas that keep every call: Summary Test Save. Symbols that match no area: LOG_AREA_RENAMED.")]
        [TestCase("LOG_NO_ERRORS;LOG_WARNINGS",
            "[LogFly] Release build for Standalone: every area keeps warnings and no errors. Areas that keep every call: none.")]
        public void ReleaseBuildSaysWhatItKeeps(string defines, string expected)
        {
            string line = BuildLogSummary.LineFor(BuildOptions.None, "Standalone", null, defines.Split(';'), AudioAndSaveAreas());

            Assert.That(line, Is.EqualTo(expected));
        }

        [TestCase(BuildOptions.None, "Release",
            "[LogFly] Release build for Standalone with UNITY_INCLUDE_INSTRUMENTATION defined: every log call is compiled in.")]
        [TestCase(BuildOptions.Development, "Release",
            "[LogFly] Development build for Standalone with UNITY_INCLUDE_INSTRUMENTATION defined: every log call is compiled in.")]
        [TestCase(BuildOptions.None, "Checked",
            "[LogFly] Release build for Standalone with Managed Code Variant Checked: every log call is compiled in.")]
        [TestCase(BuildOptions.None, null,
            "[LogFly] Release build for Standalone: every area keeps errors. Areas that keep every call: none.")]
        public void InstrumentationDefineKeepsEveryCallFromUnity6000_6On(BuildOptions options, string managedCodeVariant, string expected)
        {
            string line = BuildLogSummary.LineFor(options, "Standalone", managedCodeVariant, new[] { "UNITY_INCLUDE_INSTRUMENTATION" }, AudioAndSaveAreas());

            Assert.That(line, Is.EqualTo(expected));
        }

        [Test]
        public void ExtraScriptingDefinesCountOnlyForTheBuildThatPassesThem()
        {
            BuildLogSummary summary = new BuildLogSummary();

            summary.PrepareForBuild(ContextFor(new[] { "LOG_AREA_SUMMARY_TEST_SAVE" }));
            Assert.That(BuildLogSummary.DefinesFor(NamedBuildTarget.Standalone), Does.Contain("LOG_AREA_SUMMARY_TEST_SAVE"));

            summary.PrepareForBuild(ContextFor(null));
            Assert.That(BuildLogSummary.DefinesFor(NamedBuildTarget.Standalone), Does.Not.Contain("LOG_AREA_SUMMARY_TEST_SAVE"));
        }

        [Test]
        public void DedicatedServerBuildReadsTheServerDefines()
        {
            Assert.That(ActiveBuildSettings.TargetFor(BuildTargetGroup.Standalone, StandaloneBuildSubtarget.Server), Is.EqualTo(NamedBuildTarget.Server));
            Assert.That(ActiveBuildSettings.TargetFor(BuildTargetGroup.Standalone, StandaloneBuildSubtarget.Player), Is.EqualTo(NamedBuildTarget.Standalone));
            Assert.That(ActiveBuildSettings.TargetFor(BuildTargetGroup.Android, StandaloneBuildSubtarget.Server), Is.EqualTo(NamedBuildTarget.Android));
        }
    }
}

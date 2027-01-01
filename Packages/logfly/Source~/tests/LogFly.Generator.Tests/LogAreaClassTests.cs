using System;
using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis;
using NUnit.Framework;

namespace LogFly.Generator.Tests
{
    public class LogAreaClassTests
    {
        private const string DescribeAreas = """
            public static class Startup
            {
                public static string Describe()
                {
                    AREAS
                    string description = "";
                    foreach (LogFly.LogArea area in LogFly.LogAreas.All)
                    {
                        description += area.Name + ", " + area.ReleaseSymbol + ", " + area.DefaultLevel + "; ";
                    }

                    return description;
                }
            }
            """;

        [TestCase("[LogFly.LogArea] public static partial class AudioLog { }", "AudioLog", "Audio, LOG_AREA_AUDIO, Info; ")]
        [TestCase("[LogFly.LogArea] public static partial class Log { }", "Log", "Log, LOG_AREA_LOG, Info; ")]
        [TestCase("[LogFly.LogArea] public static partial class Catalog { }", "Catalog", "Catalog, LOG_AREA_CATALOG, Info; ")]
        [TestCase("[LogFly.LogArea] public static partial class LogoLog { }", "LogoLog", "Logo, LOG_AREA_LOGO, Info; ")]
        [TestCase("[LogFly.LogArea(null)] public static partial class AudioLog { }", "AudioLog", "Audio, LOG_AREA_AUDIO, Info; ")]
        [TestCase("[LogFly.LogArea(\"Save System\")] public static partial class SaveLog { }", "SaveLog", "Save System, LOG_AREA_SAVE_SYSTEM, Info; ")]
        [TestCase("[LogFly.LogArea(\"2D.Physics-é\")] public static partial class PhysicsLog { }", "PhysicsLog", "2D.Physics-é, LOG_AREA_2D_PHYSICS__, Info; ")]
        [TestCase("[LogFly.LogArea(\"UI \\\"Menu\\\" \\\\ {0}\")] public static partial class MenuLog { }", "MenuLog", "UI \"Menu\" \\ {0}, LOG_AREA_UI__MENU_____0_, Info; ")]
        [TestCase("[LogFly.LogArea(DefaultLevel = LogFly.LogLevel.Off)] public static partial class AudioLog { }", "AudioLog", "Audio, LOG_AREA_AUDIO, Off; ")]
        [TestCase("[LogFly.LogArea(\"Net\", DefaultLevel = LogFly.LogLevel.Verbose)] public static partial class AudioLog { }", "AudioLog", "Net, LOG_AREA_NET, Verbose; ")]
        [TestCase("[LogFly.LogArea] internal static partial class AudioLog { }", "AudioLog", "Audio, LOG_AREA_AUDIO, Info; ")]
        [TestCase("namespace Game.Sound { [LogFly.LogArea] public static partial class AudioLog { } }", "Game.Sound.AudioLog", "Audio, LOG_AREA_AUDIO, Info; ")]
        [TestCase("namespace Game.@event { [LogFly.LogArea] public static partial class @base { } }", "Game.@event.@base", "base, LOG_AREA_BASE, Info; ")]
        public void ClassBecomesAnAreaWithItsNameSymbolAndDefaultLevel(string classSource, string className, string expectedDescription)
        {
            CompiledGame game = CompiledGame.Compile(Array.Empty<string>(), classSource, DescribeCalls(className));

            Assert.That(game.WarningsAndErrors, Is.Empty);
            Assert.That(game.Run("Startup", "Describe"), Is.EqualTo(expectedDescription));
        }

        [Test]
        public void ReleaseSymbolDoesNotDependOnTheCultureOfTheBuildMachine()
        {
            CultureInfo previousCulture = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            try
            {
                CompiledGame game = CompiledGame.Compile(
                    Array.Empty<string>(), "[LogFly.LogArea] public static partial class ItemLog { }", DescribeCalls("ItemLog"));

                Assert.That(game.Run("Startup", "Describe"), Is.EqualTo("Item, LOG_AREA_ITEM, Info; "));
            }
            finally
            {
                CultureInfo.CurrentCulture = previousCulture;
            }
        }

        [Test]
        public void PartsOfOneClassGetOneSetOfLogMethods()
        {
            CompiledGame game = CompiledGame.Compile(
                Array.Empty<string>(),
                "[LogFly.LogArea] public static partial class AudioLog { }",
                "static partial class AudioLog { public static string ClipName => \"Theme\"; }",
                DescribeCalls("AudioLog"));

            Assert.That(game.WarningsAndErrors, Is.Empty);
            Assert.That(game.GeneratorResult.GeneratedSources.Length, Is.EqualTo(1));
        }

        [TestCase("[LogFly.LogArea] public static partial class AudioLog { }", "[LogFly.LogArea(\"Other\")] static partial class AudioLog { }")]
        [TestCase("[LogFly.LogArea] public static partial class AudioLog { } [LogFly.LogArea(\"Other\")] static partial class AudioLog { }", "")]
        public void AttributeOnTwoPartsStillGeneratesOneFile(string firstFile, string secondFile)
        {
            CompiledGame game = CompiledGame.Compile(Array.Empty<string>(), firstFile, secondFile);

            Assert.That(game.GeneratorResult.Exception, Is.Null);
            Assert.That(game.GeneratorResult.GeneratedSources.Length, Is.EqualTo(1));
            Assert.That(game.WarningsAndErrors.Select(diagnostic => diagnostic.Id), Is.EqualTo(new[] { "CS0579" }));
        }

        [TestCase("namespace A { [LogFly.LogArea] public static partial class AudioLog { } } namespace B { [LogFly.LogArea(\"Other\")] public static partial class AudioLog { } }", "A.AudioLog", "B.AudioLog")]
        [TestCase("namespace A { [LogFly.LogArea] public static partial class AudioLog { } } namespace a { [LogFly.LogArea(\"Other\")] public static partial class AudioLog { } }", "A.AudioLog", "a.AudioLog")]
        public void ClassesWithTheSameNameInDifferentNamespacesAreSeparateAreas(string classSource, string firstClass, string secondClass)
        {
            CompiledGame game = CompiledGame.Compile(Array.Empty<string>(), classSource, DescribeCalls(firstClass, secondClass));

            Assert.That(game.WarningsAndErrors, Is.Empty);
            Assert.That(game.Run("Startup", "Describe"), Is.EqualTo("Audio, LOG_AREA_AUDIO, Info; Other, LOG_AREA_OTHER, Info; "));
        }

        [Test]
        public void GeneratedFileIsMarkedAsGenerated()
        {
            CompiledGame game = CompiledGame.Compile(Array.Empty<string>(), "[LogFly.LogArea] public static partial class AudioLog { }");

            Assert.That(game.GeneratorResult.GeneratedSources[0].SourceText.ToString(), Does.StartWith("// <auto-generated/>"));
        }

        [TestCase("[LogFly.LogArea] public static class AudioLog { }")]
        [TestCase("[LogFly.LogArea] public partial class AudioLog { }")]
        [TestCase("[LogFly.LogArea] public class AudioLog { }")]
        [TestCase("[LogFly.LogArea] public partial record AudioLog { }")]
        [TestCase("[LogFly.LogArea] public static partial class AudioLog<T> { }")]
        [TestCase("public static partial class Sound { [LogFly.LogArea] public static partial class AudioLog { } }")]
        public void UnsupportedClassIsReportedOnItsName(string classSource)
        {
            AssertOnlyReported(classSource, "LOGFLY001", "AudioLog");
        }

        [TestCase("[LogFly.LogArea(\"\")] public static partial class AudioLog { }", "AudioLog")]
        [TestCase("[LogFly.LogArea(\" _-\")] public static partial class AudioLog { }", "AudioLog")]
        [TestCase("[LogFly.LogArea(\"Звук\")] public static partial class AudioLog { }", "AudioLog")]
        [TestCase("[LogFly.LogArea] public static partial class _Log { }", "_Log")]
        public void AreaNameWithoutALetterOrDigitForTheSymbolIsReported(string classSource, string reportedName)
        {
            AssertOnlyReported(classSource, "LOGFLY002", reportedName);
        }

        private static void AssertOnlyReported(string classSource, string id, string reportedName)
        {
            CompiledGame game = CompiledGame.Compile(Array.Empty<string>(), classSource);

            Diagnostic diagnostic = game.GeneratorResult.Diagnostics.Single();
            Assert.That(diagnostic.Id, Is.EqualTo(id));
            Assert.That(diagnostic.Severity, Is.EqualTo(DiagnosticSeverity.Error));
            Assert.That(classSource.Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length), Is.EqualTo(reportedName));
            Assert.That(game.GeneratorResult.GeneratedSources, Is.Empty);
        }

        private static string DescribeCalls(params string[] classNames)
        {
            string areas = string.Join(" ", classNames.Select((className, index) => $"LogFly.LogArea area{index} = {className}.Area; {className}.Level = {className}.Level;"));
            return DescribeAreas.Replace("AREAS", areas);
        }
    }
}

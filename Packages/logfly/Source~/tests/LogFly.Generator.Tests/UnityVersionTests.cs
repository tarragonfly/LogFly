using System;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

namespace LogFly.Generator.Tests
{
    public class UnityVersionTests
    {
        private const string AreaClass = "namespace Game.Sound { [LogFly.LogArea(\"Enemy AI\", DefaultLevel = LogFly.LogLevel.Warning)] public static partial class EnemyLog { } }";

        private static readonly string[] s_noSymbols = Array.Empty<string>();
        private static readonly string[] s_unity6000_6 = { "UNITY_6000_6_OR_NEWER" };
        private static readonly MetadataReference[] s_noReferences = Array.Empty<MetadataReference>();
        private static readonly MetadataReference[] s_unityScripting = { CompiledGame.UnityScripting };

        [TestCase("")]
        [TestCase("UNITY_6000_0_OR_NEWER;UNITY_6000_5_OR_NEWER;UNITY_EDITOR;DEVELOPMENT_BUILD;LOG_NO_ERRORS")]
        public void SourceBeforeUnity6000_6StaysTheSame(string symbols)
        {
            CompiledGame game = CompiledGame.Compile(symbols.Split(';'), AreaClass);

            string expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "expected", "EnemyLogBeforeUnity6000.6.txt"));
            Assert.That(SourceOf(game), Is.EqualTo(expected));
        }

        [Test]
        public void SourceFromUnity6000_6OnHasNoDeprecatedSymbolAndNoVersionSymbol()
        {
            string source = SourceOf(CompiledGame.Compile(s_unity6000_6, AreaClass));

            Assert.That(source, Does.Not.Contain("DEVELOPMENT_BUILD"));
            Assert.That(source, Does.Not.Contain("OR_NEWER"));
            Assert.That(source.Replace("UNITY_INCLUDE_INSTRUMENTATION", "DEVELOPMENT_BUILD"), Is.EqualTo(SourceOf(CompiledGame.Compile(s_noSymbols, AreaClass))));
        }

        [Test]
        public void AreaFieldHasNoAutoStaticsCleanupWhereUnityHasTheAttribute()
        {
            CompiledGame game = CompiledGame.Compile(s_unity6000_6, s_unityScripting, AreaClass);

            Assert.That(game.WarningsAndErrors, Is.Empty);
            Assert.That(AreaFieldAttributes(game), Is.EqualTo(new[] { "NoAutoStaticsCleanupAttribute" }));
        }

        [Test]
        public void AreaFieldHasNoAttributeWhereUnityLacksIt()
        {
            CompiledGame game = CompiledGame.Compile(s_unity6000_6, AreaClass);

            Assert.That(game.WarningsAndErrors, Is.Empty);
            Assert.That(AreaFieldAttributes(game), Is.Empty);
        }

        [Test]
        public void InternalAttributeOfAnotherAssemblyIsNotUsed()
        {
            MetadataReference plugin = CompiledGame.ReferenceFrom(
                "Plugin", "namespace Unity.Scripting.LifecycleManagement { internal sealed class NoAutoStaticsCleanupAttribute : System.Attribute { } }");

            CompiledGame game = CompiledGame.Compile(s_noSymbols, new[] { plugin }, AreaClass);

            Assert.That(game.WarningsAndErrors, Is.Empty);
            Assert.That(AreaFieldAttributes(game), Is.Empty);
        }

        [Test]
        public void SourceFollowsTheUnityVersionWhenOneDriverCompilesSeveralTimes()
        {
            GeneratorDriver driver = CSharpGeneratorDriver.Create(new LogAreaGenerator());
            (string[] Symbols, MetadataReference[] ExtraReferences)[] compilations =
            {
                (s_noSymbols, s_noReferences),
                (s_unity6000_6, s_noReferences),
                (s_unity6000_6, s_unityScripting),
                (s_noSymbols, s_unityScripting),
                (s_noSymbols, s_noReferences)
            };

            foreach ((string[] symbols, MetadataReference[] extraReferences) in compilations)
            {
                string source = SourceOf(CompiledGame.CompileWith(ref driver, symbols, extraReferences, AreaClass));

                Assert.That(source, Is.EqualTo(SourceOf(CompiledGame.Compile(symbols, extraReferences, AreaClass))));
                Assert.That(source.Contains("UNITY_INCLUDE_INSTRUMENTATION"), Is.EqualTo(symbols == s_unity6000_6));
                Assert.That(source.Contains("NoAutoStaticsCleanup"), Is.EqualTo(extraReferences == s_unityScripting));
            }
        }

        [Test]
        public void AreaFieldAttributeFollowsTheReferencesWhenTheSourcesStayTheSame()
        {
            GeneratorDriver driver = CSharpGeneratorDriver.Create(new LogAreaGenerator());
            CompiledGame game = CompiledGame.CompileWith(ref driver, s_unity6000_6, s_noReferences, AreaClass);
            Compilation userCode = game.Compilation.RemoveSyntaxTrees(game.GeneratorResult.GeneratedSources.Select(generated => generated.SyntaxTree));

            foreach (bool hasAttributeType in new[] { true, false, true })
            {
                driver = driver.RunGenerators(hasAttributeType ? userCode.AddReferences(CompiledGame.UnityScripting) : userCode);
                string source = driver.GetRunResult().Results.Single().GeneratedSources.Single().SourceText.ToString();

                Assert.That(source.Contains("NoAutoStaticsCleanup"), Is.EqualTo(hasAttributeType));
            }
        }

        private static string[] AreaFieldAttributes(CompiledGame game)
        {
            return game.Compilation.GetTypeByMetadataName("Game.Sound.EnemyLog").GetMembers("Area").Single().GetAttributes()
                .Select(attribute => attribute.AttributeClass.Name)
                .ToArray();
        }

        private static string SourceOf(CompiledGame game)
        {
            return game.GeneratorResult.GeneratedSources.Single().SourceText.ToString();
        }
    }
}

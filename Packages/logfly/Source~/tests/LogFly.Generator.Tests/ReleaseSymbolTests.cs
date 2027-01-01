using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using NUnit.Framework;

namespace LogFly.Generator.Tests
{
    public class ReleaseSymbolTests
    {
        private const string Game = """
            using System;
            using System.Collections.Generic;
            using LogFly;
            using UnityEngine;

            namespace Game
            {
                [LogArea]
                public static partial class AudioLog { }

                [LogArea("Save System")]
                public static partial class SaveLog { }

                public static class Startup
                {
                    private static readonly List<string> s_evaluated = new List<string>();

                    public static string[] CallEveryLogMethod()
                    {
                        AudioLog.Verbose(Evaluate("Audio.Verbose"));
                        AudioLog.Info(Evaluate("Audio.Info"));
                        AudioLog.Warning(Evaluate("Audio.Warning"));
                        AudioLog.Error(Evaluate("Audio.Error"));
                        AudioLog.Exception(new InvalidOperationException(Evaluate("Audio.Exception")));
                        SaveLog.Verbose(Evaluate("Save.Verbose"));
                        SaveLog.Info(Evaluate("Save.Info"));
                        SaveLog.Warning(Evaluate("Save.Warning"));
                        SaveLog.Error(Evaluate("Save.Error"));
                        SaveLog.Exception(new InvalidOperationException(Evaluate("Save.Exception")));
                        return new[] { string.Join(" ", s_evaluated), string.Join(" | ", Debug.unityLogger.Entries) };
                    }

                    public static string[] AskWhichLevelsAreEnabled()
                    {
                        string enabled = EnabledLevels(AudioLog.IsEnabled);
                        List<string> registered = new List<string>();
                        foreach (LogArea area in LogAreas.All)
                        {
                            registered.Add(area.Name);
                        }

                        return new[] { enabled, string.Join(" ", registered) };
                    }

                    public static string[] AskWhichLevelsAreEnabledWithBothAreasAtVerbose()
                    {
                        AudioLog.Level = LogLevel.Verbose;
                        SaveLog.Level = LogLevel.Verbose;
                        return new[] { EnabledLevels(AudioLog.IsEnabled), EnabledLevels(SaveLog.IsEnabled) };
                    }

                    private static string EnabledLevels(Func<LogLevel, bool> isEnabled)
                    {
                        List<string> enabled = new List<string>();
                        foreach (LogLevel level in new[] { LogLevel.Verbose, LogLevel.Info, LogLevel.Warning, LogLevel.Error, LogLevel.Off })
                        {
                            if (isEnabled(level))
                            {
                                enabled.Add(level.ToString());
                            }
                        }

                        return string.Join(" ", enabled);
                    }

                    private static string Evaluate(string message)
                    {
                        s_evaluated.Add(message);
                        return message;
                    }
                }
            }
            """;

        private const string EveryAudioCall = "Audio.Verbose Audio.Info Audio.Warning Audio.Error Audio.Exception";
        private const string EverySaveCall = "Save.Verbose Save.Info Save.Warning Save.Error Save.Exception";
        private const string AudioFromInfo = "Log: [Audio] Audio.Info | Warning: [Audio] Audio.Warning | Error: [Audio] Audio.Error | Exception: Audio.Exception";
        private const string SaveFromInfo = "Log: [Save System] Save.Info | Warning: [Save System] Save.Warning | Error: [Save System] Save.Error | Exception: Save.Exception";
        private const string EveryCall = EveryAudioCall + " " + EverySaveCall;
        private const string EveryMessageFromInfo = AudioFromInfo + " | " + SaveFromInfo;
        private const string AudioErrorCalls = "Audio.Error Audio.Exception";
        private const string SaveErrorCalls = "Save.Error Save.Exception";
        private const string AudioErrorMessages = "Error: [Audio] Audio.Error | Exception: Audio.Exception";
        private const string SaveErrorMessages = "Error: [Save System] Save.Error | Exception: Save.Exception";
        private const string EveryLevel = "Verbose Info Warning Error";

        [TestCase("", AudioErrorCalls + " " + SaveErrorCalls, AudioErrorMessages + " | " + SaveErrorMessages, "Error", "Error")]
        [TestCase(
            "LOG_WARNINGS",
            "Audio.Warning Audio.Error Audio.Exception Save.Warning Save.Error Save.Exception",
            "Warning: [Audio] Audio.Warning | " + AudioErrorMessages + " | Warning: [Save System] Save.Warning | " + SaveErrorMessages,
            "Warning Error",
            "Warning Error")]
        [TestCase("LOG_AREA_AUDIO", EveryAudioCall + " " + SaveErrorCalls, AudioFromInfo + " | " + SaveErrorMessages, EveryLevel, "Error")]
        [TestCase("LOG_AREA_SAVE_SYSTEM", AudioErrorCalls + " " + EverySaveCall, AudioErrorMessages + " | " + SaveFromInfo, "Error", EveryLevel)]
        [TestCase("LOG_NO_ERRORS", "", "", "", "")]
        [TestCase("LOG_NO_ERRORS;LOG_AREA_AUDIO", EveryAudioCall, AudioFromInfo, EveryLevel, "")]
        [TestCase(
            "LOG_NO_ERRORS;LOG_WARNINGS",
            "Audio.Warning Save.Warning",
            "Warning: [Audio] Audio.Warning | Warning: [Save System] Save.Warning",
            "Warning",
            "Warning")]
        [TestCase("DEVELOPMENT_BUILD", EveryCall, EveryMessageFromInfo, EveryLevel, EveryLevel)]
        [TestCase("UNITY_EDITOR", EveryCall, EveryMessageFromInfo, EveryLevel, EveryLevel)]
        [TestCase("DEVELOPMENT_BUILD;LOG_NO_ERRORS", EveryCall, EveryMessageFromInfo, EveryLevel, EveryLevel)]
        [TestCase("UNITY_EDITOR;LOG_NO_ERRORS", EveryCall, EveryMessageFromInfo, EveryLevel, EveryLevel)]
        [TestCase("UNITY_INCLUDE_INSTRUMENTATION", AudioErrorCalls + " " + SaveErrorCalls, AudioErrorMessages + " | " + SaveErrorMessages, "Error", "Error")]
        [TestCase("UNITY_6000_6_OR_NEWER", AudioErrorCalls + " " + SaveErrorCalls, AudioErrorMessages + " | " + SaveErrorMessages, "Error", "Error")]
        [TestCase("UNITY_6000_6_OR_NEWER;DEVELOPMENT_BUILD", AudioErrorCalls + " " + SaveErrorCalls, AudioErrorMessages + " | " + SaveErrorMessages, "Error", "Error")]
        [TestCase("UNITY_6000_6_OR_NEWER;DEVELOPMENT_BUILD;LOG_NO_ERRORS", "", "", "", "")]
        [TestCase("UNITY_6000_6_OR_NEWER;UNITY_INCLUDE_INSTRUMENTATION", EveryCall, EveryMessageFromInfo, EveryLevel, EveryLevel)]
        [TestCase("UNITY_6000_6_OR_NEWER;UNITY_INCLUDE_INSTRUMENTATION;LOG_NO_ERRORS", EveryCall, EveryMessageFromInfo, EveryLevel, EveryLevel)]
        [TestCase("UNITY_6000_6_OR_NEWER;UNITY_EDITOR;LOG_NO_ERRORS", EveryCall, EveryMessageFromInfo, EveryLevel, EveryLevel)]
        [TestCase(
            "UNITY_6000_6_OR_NEWER;LOG_WARNINGS",
            "Audio.Warning Audio.Error Audio.Exception Save.Warning Save.Error Save.Exception",
            "Warning: [Audio] Audio.Warning | " + AudioErrorMessages + " | Warning: [Save System] Save.Warning | " + SaveErrorMessages,
            "Warning Error",
            "Warning Error")]
        [TestCase("UNITY_6000_6_OR_NEWER;LOG_AREA_AUDIO", EveryAudioCall + " " + SaveErrorCalls, AudioFromInfo + " | " + SaveErrorMessages, EveryLevel, "Error")]
        [TestCase("UNITY_6000_6_OR_NEWER;LOG_NO_ERRORS", "", "", "", "")]
        [TestCase("UNITY_6000_6_OR_NEWER;LOG_NO_ERRORS;LOG_AREA_AUDIO", EveryAudioCall, AudioFromInfo, EveryLevel, "")]
        [TestCase(
            "UNITY_6000_6_OR_NEWER;LOG_NO_ERRORS;LOG_WARNINGS",
            "Audio.Warning Save.Warning",
            "Warning: [Audio] Audio.Warning | Warning: [Save System] Save.Warning",
            "Warning",
            "Warning")]
        public void SymbolsDecideWhichCallsAreCompiledIn(
            string symbols, string evaluatedMessages, string writtenMessages, string audioLevels, string saveLevels)
        {
            CompiledGame game = CompiledGame.Compile(Split(symbols), Game);

            Assert.That(game.WarningsAndErrors, Is.Empty);
            Assert.That(game.Run("Game.Startup", "CallEveryLogMethod"), Is.EqualTo(new[] { evaluatedMessages, writtenMessages }));
            Assert.That(game.Run("Game.Startup", "AskWhichLevelsAreEnabledWithBothAreasAtVerbose"), Is.EqualTo(new[] { audioLevels, saveLevels }));
        }

        [TestCase("", "Error", "Audio")]
        [TestCase("LOG_AREA_SAVE_SYSTEM", "Error", "Audio")]
        [TestCase("LOG_WARNINGS", "Warning Error", "Audio")]
        [TestCase("LOG_AREA_AUDIO", "Info Warning Error", "Audio")]
        [TestCase("LOG_NO_ERRORS", "", "")]
        [TestCase("LOG_NO_ERRORS;LOG_AREA_SAVE_SYSTEM", "", "")]
        [TestCase("LOG_NO_ERRORS;LOG_WARNINGS", "Warning", "Audio")]
        [TestCase("DEVELOPMENT_BUILD", "Info Warning Error", "Audio")]
        [TestCase("UNITY_EDITOR", "Info Warning Error", "Audio")]
        public void IsEnabledIsFalseForLevelsThatAreNotCompiledIn(string symbols, string enabledLevels, string registeredAreas)
        {
            CompiledGame game = CompiledGame.Compile(Split(symbols), Game);

            string[] result = (string[])game.Run("Game.Startup", "AskWhichLevelsAreEnabled");

            Assert.That(result, Is.EqualTo(new[] { enabledLevels, registeredAreas }));
        }

        [TestCase("", "Verbose", "UNITY_EDITOR", "DEVELOPMENT_BUILD", "LOG_AREA_AUDIO")]
        [TestCase("", "Info", "UNITY_EDITOR", "DEVELOPMENT_BUILD", "LOG_AREA_AUDIO")]
        [TestCase("", "Warning", "UNITY_EDITOR", "DEVELOPMENT_BUILD", "LOG_AREA_AUDIO", "LOG_WARNINGS")]
        [TestCase("", "Error")]
        [TestCase("", "Exception")]
        [TestCase("LOG_NO_ERRORS", "Verbose", "UNITY_EDITOR", "DEVELOPMENT_BUILD", "LOG_AREA_AUDIO")]
        [TestCase("LOG_NO_ERRORS", "Info", "UNITY_EDITOR", "DEVELOPMENT_BUILD", "LOG_AREA_AUDIO")]
        [TestCase("LOG_NO_ERRORS", "Warning", "UNITY_EDITOR", "DEVELOPMENT_BUILD", "LOG_AREA_AUDIO", "LOG_WARNINGS")]
        [TestCase("LOG_NO_ERRORS", "Error", "UNITY_EDITOR", "DEVELOPMENT_BUILD", "LOG_AREA_AUDIO")]
        [TestCase("LOG_NO_ERRORS", "Exception", "UNITY_EDITOR", "DEVELOPMENT_BUILD", "LOG_AREA_AUDIO")]
        [TestCase("UNITY_6000_6_OR_NEWER", "Verbose", "UNITY_EDITOR", "UNITY_INCLUDE_INSTRUMENTATION", "LOG_AREA_AUDIO")]
        [TestCase("UNITY_6000_6_OR_NEWER", "Info", "UNITY_EDITOR", "UNITY_INCLUDE_INSTRUMENTATION", "LOG_AREA_AUDIO")]
        [TestCase("UNITY_6000_6_OR_NEWER", "Warning", "UNITY_EDITOR", "UNITY_INCLUDE_INSTRUMENTATION", "LOG_AREA_AUDIO", "LOG_WARNINGS")]
        [TestCase("UNITY_6000_6_OR_NEWER", "Error")]
        [TestCase("UNITY_6000_6_OR_NEWER", "Exception")]
        [TestCase("UNITY_6000_6_OR_NEWER;LOG_NO_ERRORS", "Error", "UNITY_EDITOR", "UNITY_INCLUDE_INSTRUMENTATION", "LOG_AREA_AUDIO")]
        [TestCase("UNITY_6000_6_OR_NEWER;LOG_NO_ERRORS", "Exception", "UNITY_EDITOR", "UNITY_INCLUDE_INSTRUMENTATION", "LOG_AREA_AUDIO")]
        public void LogMethodHasExactlyItsConditionalSymbolsAndIsHiddenInCallstacks(
            string definedSymbols, string methodName, params string[] expectedSymbols)
        {
            CompiledGame game = CompiledGame.Compile(Split(definedSymbols), Game);
            ISymbol method = game.Compilation.GetTypeByMetadataName("Game.AudioLog").GetMembers(methodName).Single();

            string[] symbols = method.GetAttributes()
                .Where(attribute => attribute.AttributeClass.Name == "ConditionalAttribute")
                .Select(attribute => (string)attribute.ConstructorArguments[0].Value)
                .ToArray();

            Assert.That(symbols, Is.EquivalentTo(expectedSymbols));
            Assert.That(method.GetAttributes().Select(attribute => attribute.AttributeClass.Name), Does.Contain("HideInCallstackAttribute"));
        }

        private static string[] Split(string symbols)
        {
            return symbols.Split(';', StringSplitOptions.RemoveEmptyEntries);
        }
    }
}

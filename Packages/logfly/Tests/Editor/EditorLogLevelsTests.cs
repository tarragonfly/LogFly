using System;
using System.Collections.Generic;
using LogFly.Editor;
using NUnit.Framework;
using UnityEditor;

namespace LogFly.Tests
{
    public class EditorLogLevelsTests
    {
        [Test]
        public void ClassThatNothingCalledIsRegisteredWhenScriptsLoad()
        {
            Assert.That(LogAreas.TryFind("Never Called", out _), Is.True);
        }

        [Test]
        public void LevelsSetInPlayModeAreResetOnlyWhenEditModeIsBack()
        {
            LogArea area = LogAreas.Register($"Test {Guid.NewGuid()}", "LOG_AREA_TEST", LogLevel.Warning);
            area.Level = LogLevel.Off;

            EditorLogLevels.ResetLevelsAfterPlayMode(PlayModeStateChange.ExitingPlayMode);
            Assert.That(area.Level, Is.EqualTo(LogLevel.Off));

            EditorLogLevels.ResetLevelsAfterPlayMode(PlayModeStateChange.EnteredEditMode);
            Assert.That(area.Level, Is.EqualTo(LogLevel.Warning));
        }

        [Test]
        public void OnlyAreasThatClassesDeclareWithDifferentDefaultLevelsAreReported()
        {
            LogArea differing = LogAreas.Register($"Test {Guid.NewGuid()}", "LOG_AREA_TEST", LogLevel.Info);
            LogArea agreeing = LogAreas.Register($"Test {Guid.NewGuid()}", "LOG_AREA_TEST", LogLevel.Info);
            DeclaredLogArea[] declaredAreas =
            {
                new DeclaredLogArea(typeof(TestLog), differing, LogLevel.Info),
                new DeclaredLogArea(typeof(NeverCalledLog), differing, LogLevel.Error),
                new DeclaredLogArea(typeof(TestLog), agreeing, LogLevel.Info),
                new DeclaredLogArea(typeof(NeverCalledLog), agreeing, LogLevel.Info)
            };

            Dictionary<string, DeclaredLogArea[]> reported = DeclaredLogArea.WithDifferentDefaultLevels(declaredAreas);

            Assert.That(reported.Keys, Is.EquivalentTo(new[] { differing.Name }));
            Assert.That(reported[differing.Name].Length, Is.EqualTo(2));
        }
    }
}

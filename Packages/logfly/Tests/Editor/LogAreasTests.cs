using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;

namespace LogFly.Tests
{
    public class LogAreasTests
    {
        private string _name;

        [SetUp]
        public void CreateUnusedAreaName()
        {
            _name = $"Test {Guid.NewGuid()}";
        }

        [TearDown]
        public void RemoveStartLevel()
        {
            LogAreas.RemoveStartLevel(_name);
        }

        [Test]
        public void SecondRegistrationReturnsTheFirstAreaUnchanged()
        {
            LogArea first = LogAreas.Register(_name, "LOG_AREA_FIRST", LogLevel.Warning);
            first.Level = LogLevel.Off;
            LogArea second = LogAreas.Register(_name, "LOG_AREA_SECOND", LogLevel.Verbose);

            Assert.That(second, Is.SameAs(first));
            Assert.That(first.ReleaseSymbol, Is.EqualTo("LOG_AREA_FIRST"));
            Assert.That(first.DefaultLevel, Is.EqualTo(LogLevel.Warning));
            Assert.That(first.Level, Is.EqualTo(LogLevel.Off));
            Assert.That(LogAreas.All.Count(area => area.Name == _name), Is.EqualTo(1));
        }

        [Test]
        public void OnlyRegisteredAreasAreFound()
        {
            Assert.That(LogAreas.TryFind(_name, out LogArea missingArea), Is.False);
            Assert.That(missingArea, Is.Null);

            LogArea area = LogAreas.Register(_name, "LOG_AREA_TEST", LogLevel.Info);

            Assert.That(LogAreas.TryFind(_name, out LogArea foundArea), Is.True);
            Assert.That(foundArea, Is.SameAs(area));
        }

        [Test]
        public void ThreadsThatRegisterTheSameNamesShareOneAreaForEachName()
        {
            const int ThreadCount = 8;
            const int NameCount = 50;
            LogArea[,] registeredAreas = new LogArea[ThreadCount, NameCount];
            using Barrier start = new Barrier(ThreadCount);

            Task[] threads = Enumerable.Range(0, ThreadCount).Select(thread => Task.Factory.StartNew(() =>
            {
                start.SignalAndWait();
                for (int step = 0; step < NameCount; step++)
                {
                    int number = (step + thread * 7) % NameCount;
                    registeredAreas[thread, number] = LogAreas.Register($"{_name} {number}", "LOG_AREA_TEST", LogLevel.Info);
                    Assert.That(LogAreas.All.Contains(registeredAreas[thread, number]), Is.True);
                    Assert.That(LogAreas.TryFind($"{_name} {number}", out _), Is.True);
                }
            }, TaskCreationOptions.LongRunning)).ToArray();
            Task.WaitAll(threads);

            for (int number = 0; number < NameCount; number++)
            {
                LogArea[] sameName = LogAreas.All.Where(area => area.Name == $"{_name} {number}").ToArray();
                Assert.That(sameName.Length, Is.EqualTo(1));
                for (int thread = 0; thread < ThreadCount; thread++)
                {
                    Assert.That(registeredAreas[thread, number], Is.SameAs(sameName[0]));
                }
            }
        }

        [Test]
        public void StartLevelChangesARegisteredAreaAtOnceUntilItIsRemoved()
        {
            LogArea area = LogAreas.Register(_name, "LOG_AREA_TEST", LogLevel.Warning);

            LogAreas.SetStartLevel(_name, LogLevel.Verbose);
            Assert.That(area.Level, Is.EqualTo(LogLevel.Verbose));

            LogAreas.RemoveStartLevel(_name);
            Assert.That(area.Level, Is.EqualTo(LogLevel.Warning));
        }

        [Test]
        public void StartLevelAppliesToAnAreaThatRegistersLater()
        {
            LogAreas.SetStartLevel(_name, LogLevel.Off);

            LogArea area = LogAreas.Register(_name, "LOG_AREA_TEST", LogLevel.Warning);

            Assert.That(area.Level, Is.EqualTo(LogLevel.Off));
            Assert.That(area.DefaultLevel, Is.EqualTo(LogLevel.Warning));
        }

        [Test]
        public void ResetPutsLevelsSetByGameCodeBackToTheirStartLevels()
        {
            LogArea area = LogAreas.Register(_name, "LOG_AREA_TEST", LogLevel.Warning);
            LogArea areaWithoutStartLevel = LogAreas.Register(_name + " default", "LOG_AREA_TEST", LogLevel.Error);
            LogAreas.SetStartLevel(_name, LogLevel.Verbose);
            area.Level = LogLevel.Off;
            areaWithoutStartLevel.Level = LogLevel.Off;

            LogAreas.ResetLevelsToStartLevels();

            Assert.That(area.Level, Is.EqualTo(LogLevel.Verbose));
            Assert.That(areaWithoutStartLevel.Level, Is.EqualTo(LogLevel.Error));
            Assert.That(LogAreas.All, Does.Contain(area));
        }

        [Test]
        public void PlayerNeverResetsLevels()
        {
            MethodInfo reset = typeof(LogAreas).GetMethod(nameof(LogAreas.ResetLevelsToStartLevels), BindingFlags.Static | BindingFlags.NonPublic);

            Assert.That(reset.GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>(), Is.Null);
        }
    }
}

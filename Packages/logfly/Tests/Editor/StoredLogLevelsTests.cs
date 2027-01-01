using LogFly.Editor;
using NUnit.Framework;
using UnityEditor;

namespace LogFly.Tests
{
    public class StoredLogLevelsTests
    {
        private const string KeyPrefix = "LogFly.Tests.";

        private readonly StoredLogLevels _storedLevels = new StoredLogLevels(KeyPrefix);
        private LogArea _area;
        private LogArea _otherArea;

        [SetUp]
        public void RegisterAreasAtTheirDefaultLevels()
        {
            _area = LogAreas.Register("Stored Level Test", "LOG_AREA_STORED_LEVEL_TEST", LogLevel.Info);
            _otherArea = LogAreas.Register("Stored Level Test\nsecond line, 100%", "LOG_AREA_STORED_LEVEL_TEST_2", LogLevel.Warning);
            _storedLevels.ResetAll();
        }

        [TearDown]
        public void RemoveTestValuesAndApplyTheProjectLevelsAgain()
        {
            _storedLevels.ResetAll();
            StoredLogLevels.ForThisProject.ApplyAll();
        }

        [Test]
        public void SetStoresTheLevelUnderAKeyWithTheAreaName()
        {
            _storedLevels.Set(_area, LogLevel.Verbose);

            Assert.That(_area.Level, Is.EqualTo(LogLevel.Verbose));
            Assert.That(StoredValue(_area), Is.EqualTo("Verbose"));
        }

        [Test]
        public void StoredLevelSurvivesTheLevelReset()
        {
            _storedLevels.Set(_area, LogLevel.Off);
            _area.Level = LogLevel.Verbose;

            LogAreas.ResetLevelsToStartLevels();

            Assert.That(_area.Level, Is.EqualTo(LogLevel.Off));
        }

        [Test]
        public void StoredLevelsBecomeTheStartLevelsAgainAfterAReload()
        {
            _storedLevels.Set(_area, LogLevel.Error);
            _storedLevels.Set(_otherArea, LogLevel.Verbose);
            LogAreas.RemoveStartLevel(_area.Name);
            LogAreas.RemoveStartLevel(_otherArea.Name);

            new StoredLogLevels(KeyPrefix).ApplyAll();

            Assert.That(_area.Level, Is.EqualTo(LogLevel.Error));
            Assert.That(_otherArea.Level, Is.EqualTo(LogLevel.Verbose));
        }

        [Test]
        public void SettingTheDefaultLevelRemovesTheStoredValue()
        {
            _storedLevels.Set(_area, LogLevel.Off);

            _storedLevels.Set(_area, LogLevel.Info);
            _storedLevels.ApplyAll();

            Assert.That(_area.Level, Is.EqualTo(LogLevel.Info));
            Assert.That(StoredValue(_area), Is.Null.Or.Empty);
        }

        [Test]
        public void ResetAllRemovesEveryStoredValueAndResetsEveryArea()
        {
            _storedLevels.Set(_area, LogLevel.Off);
            _otherArea.Level = LogLevel.Off;

            _storedLevels.ResetAll();
            _storedLevels.ApplyAll();

            Assert.That(_area.Level, Is.EqualTo(LogLevel.Info));
            Assert.That(_otherArea.Level, Is.EqualTo(LogLevel.Warning));
            Assert.That(StoredValue(_area), Is.Null.Or.Empty);
        }

        private static string StoredValue(LogArea area)
        {
            return EditorUserSettings.GetConfigValue(KeyPrefix + "Level." + area.Name);
        }
    }
}

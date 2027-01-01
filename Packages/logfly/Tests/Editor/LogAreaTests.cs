using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace LogFly.Tests
{
    public class LogAreaTests
    {
        private static LogArea RegisterArea(LogLevel level)
        {
            return LogAreas.Register($"Test {Guid.NewGuid()}", "LOG_AREA_TEST", level);
        }

        [TestCase(LogLevel.Verbose, LogType.Log)]
        [TestCase(LogLevel.Info, LogType.Log)]
        [TestCase(LogLevel.Warning, LogType.Warning)]
        [TestCase(LogLevel.Error, LogType.Error)]
        public void MessageHasTheAreaNameAndTheLogTypeOfItsLevel(LogLevel level, LogType expectedType)
        {
            LogArea area = RegisterArea(LogLevel.Verbose);

            LogAssert.Expect(expectedType, $"[{area.Name}] Loaded {{0}} slots");
            area.Write(level, "Loaded {0} slots", null);

            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void OnlyMessagesAtOrAboveTheAreaLevelAreWritten(
            [Values(LogLevel.Verbose, LogLevel.Info, LogLevel.Warning, LogLevel.Error, LogLevel.Off)] LogLevel areaLevel,
            [Values(LogLevel.Verbose, LogLevel.Info, LogLevel.Warning, LogLevel.Error, LogLevel.Off)] LogLevel messageLevel)
        {
            LogArea area = RegisterArea(LogLevel.Info);
            area.Level = areaLevel;
            bool isWritten = messageLevel != LogLevel.Off && messageLevel >= areaLevel;

            using RecordingLogHandler log = new RecordingLogHandler();
            area.Write(messageLevel, "message", null);

            Assert.That(area.IsEnabled(messageLevel), Is.EqualTo(isWritten));
            Assert.That(log.Messages.Count, Is.EqualTo(isWritten ? 1 : 0));
        }

        [TestCase(LogLevel.Verbose, true)]
        [TestCase(LogLevel.Error, true)]
        [TestCase(LogLevel.Off, false)]
        public void ExceptionIsWrittenUnlessTheAreaIsOff(LogLevel areaLevel, bool isWritten)
        {
            LogArea area = RegisterArea(areaLevel);
            Exception exception = new InvalidOperationException("Slot 3 is damaged");

            using RecordingLogHandler log = new RecordingLogHandler();
            area.WriteException(exception, null);

            Assert.That(log.Exceptions.Count, Is.EqualTo(isWritten ? 1 : 0));
            if (isWritten)
            {
                Assert.That(log.Exceptions[0].Exception, Is.SameAs(exception));
            }
        }

        [Test]
        public void ContextObjectReachesTheLogger()
        {
            LogArea area = RegisterArea(LogLevel.Info);
            GameObject context = new GameObject("Log context");
            try
            {
                using RecordingLogHandler log = new RecordingLogHandler();
                area.Write(LogLevel.Info, "message", context);
                area.WriteException(new InvalidOperationException(), context);

                Assert.That(log.Messages[0].Context, Is.SameAs(context));
                Assert.That(log.Exceptions[0].Context, Is.SameAs(context));
            }
            finally
            {
                Object.DestroyImmediate(context);
            }
        }

        [Test]
        public void DisabledUnityLoggerSilencesMessagesAndExceptions()
        {
            LogArea area = RegisterArea(LogLevel.Verbose);
            bool wasEnabled = Debug.unityLogger.logEnabled;
            Debug.unityLogger.logEnabled = false;
            try
            {
                using RecordingLogHandler log = new RecordingLogHandler();
                area.Write(LogLevel.Error, "message", null);
                area.WriteException(new InvalidOperationException(), null);

                Assert.That(log.Messages, Is.Empty);
                Assert.That(log.Exceptions, Is.Empty);
            }
            finally
            {
                Debug.unityLogger.logEnabled = wasEnabled;
            }
        }

        [Test]
        public void ConstantMessageBelowTheAreaLevelAllocatesNothing()
        {
            LogArea area = RegisterArea(LogLevel.Error);
            TestLog.Level = LogLevel.Error;
            try
            {
                AssertSecondCallAllocatesNothing(() => area.Write(LogLevel.Warning, "message", null));
                AssertSecondCallAllocatesNothing(() => TestLog.Info("message"));
            }
            finally
            {
                TestLog.Level = TestLog.Area.DefaultLevel;
            }
        }

        private static void AssertSecondCallAllocatesNothing(TestDelegate writeBelowTheAreaLevel)
        {
            writeBelowTheAreaLevel();
            Assert.That(writeBelowTheAreaLevel, Is.Not.AllocatingGCMemory());
        }
    }
}

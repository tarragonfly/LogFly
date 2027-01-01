using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace LogFly.Tests
{
    public class ConsoleCallSiteTests
    {
        private const BindingFlags AnyMember = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        [Test]
        public void ConsoleEntryPointsAtTheCallOfTheGeneratedMethod()
        {
            string message = $"Console entry {Guid.NewGuid()}";
            LogAssert.Expect(LogType.Error, new Regex(message));

            TestLog.Info(message + " info"); int infoLine = CallerLine();
            TestLog.Warning(message + " warning"); int warningLine = CallerLine();
            TestLog.Error(message + " error"); int errorLine = CallerLine();

            AssertConsoleEntry(message + " info", infoLine);
            AssertConsoleEntry(message + " warning", warningLine);
            AssertConsoleEntry(message + " error", errorLine);
        }

        private static int CallerLine([CallerLineNumber] int line = 0)
        {
            return line;
        }

        private static void AssertConsoleEntry(string message, int expectedLine)
        {
            Type logEntries = InconclusiveIfMissing(typeof(EditorWindow).Assembly.GetType("UnityEditor.LogEntries"), "UnityEditor.LogEntries");
            Type logEntry = InconclusiveIfMissing(typeof(EditorWindow).Assembly.GetType("UnityEditor.LogEntry"), "UnityEditor.LogEntry");
            MethodInfo startGettingEntries = InconclusiveIfMissing(logEntries.GetMethod("StartGettingEntries", AnyMember), "LogEntries.StartGettingEntries");
            MethodInfo getEntry = InconclusiveIfMissing(logEntries.GetMethod("GetEntryInternal", AnyMember), "LogEntries.GetEntryInternal");
            MethodInfo endGettingEntries = InconclusiveIfMissing(logEntries.GetMethod("EndGettingEntries", AnyMember), "LogEntries.EndGettingEntries");
            FieldInfo messageField = InconclusiveIfMissing(logEntry.GetField("message", AnyMember), "LogEntry.message");
            FieldInfo fileField = InconclusiveIfMissing(logEntry.GetField("file", AnyMember), "LogEntry.file");
            FieldInfo lineField = InconclusiveIfMissing(logEntry.GetField("line", AnyMember), "LogEntry.line");

            object entry = Activator.CreateInstance(logEntry);
            bool isFound = false;
            int entryCount = (int)startGettingEntries.Invoke(null, null);
            try
            {
                for (int row = entryCount - 1; row >= 0 && !isFound; row--)
                {
                    getEntry.Invoke(null, new object[] { row, entry });
                    isFound = ((string)messageField.GetValue(entry)).Contains(message);
                }
            }
            finally
            {
                endGettingEntries.Invoke(null, null);
            }

            Assert.That(isFound, Is.True, $"The Console doesn't list '{message}'. A search text or a switched off log type in the Console window hides it.");
            Assert.That((string)fileField.GetValue(entry), Does.EndWith(nameof(ConsoleCallSiteTests) + ".cs"));
            Assert.That((int)lineField.GetValue(entry), Is.EqualTo(expectedLine));
        }

        private static T InconclusiveIfMissing<T>(T member, string memberName) where T : MemberInfo
        {
            if (member == null)
            {
                Assert.Inconclusive($"This Unity version has no {memberName}.");
            }

            return member;
        }
    }
}

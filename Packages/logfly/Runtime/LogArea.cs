using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LogFly
{
    public sealed class LogArea
    {
        private readonly string _messagePrefix;

        internal LogArea(string name, string releaseSymbol, LogLevel defaultLevel, LogLevel startLevel)
        {
            Name = name;
            ReleaseSymbol = releaseSymbol;
            DefaultLevel = defaultLevel;
            Level = startLevel;
            _messagePrefix = "[" + name + "] ";
        }

        public string Name { get; }

        public string ReleaseSymbol { get; }

        public LogLevel DefaultLevel { get; }

        public LogLevel Level { get; set; }

        public bool IsEnabled(LogLevel level)
        {
            return level >= Level && level < LogLevel.Off;
        }

        [HideInCallstack]
        public void Write(LogLevel level, string message, Object context)
        {
            if (!IsEnabled(level))
            {
                return;
            }

            object prefixedMessage = _messagePrefix + message;
            Debug.unityLogger.Log(LogTypeFor(level), prefixedMessage, context);
        }

        [HideInCallstack]
        public void WriteException(Exception exception, Object context)
        {
            if (IsEnabled(LogLevel.Error))
            {
                Debug.unityLogger.LogException(exception, context);
            }
        }

        private static LogType LogTypeFor(LogLevel level)
        {
            return level switch
            {
                LogLevel.Warning => LogType.Warning,
                LogLevel.Error => LogType.Error,
                _ => LogType.Log
            };
        }
    }
}

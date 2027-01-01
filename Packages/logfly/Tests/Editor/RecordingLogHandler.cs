using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LogFly.Tests
{
    internal sealed class RecordingLogHandler : ILogHandler, IDisposable
    {
        private readonly ILogHandler _previousHandler;

        public RecordingLogHandler()
        {
            _previousHandler = Debug.unityLogger.logHandler;
            Debug.unityLogger.logHandler = this;
        }

        public List<(LogType Type, string Message, Object Context)> Messages { get; } = new List<(LogType, string, Object)>();

        public List<(Exception Exception, Object Context)> Exceptions { get; } = new List<(Exception, Object)>();

        public void LogFormat(LogType logType, Object context, string format, params object[] args)
        {
            Messages.Add((logType, string.Format(format, args), context));
        }

        public void LogException(Exception exception, Object context)
        {
            Exceptions.Add((exception, context));
        }

        public void Dispose()
        {
            Debug.unityLogger.logHandler = _previousHandler;
        }
    }
}

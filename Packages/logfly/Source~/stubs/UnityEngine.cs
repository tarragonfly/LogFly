using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public class Object
    {
    }

    public enum LogType
    {
        Error,
        Assert,
        Warning,
        Log,
        Exception
    }

    public sealed class Logger
    {
        public List<string> Entries { get; } = new List<string>();

        public void Log(LogType logType, object message, Object context)
        {
            Entries.Add($"{logType}: {message}");
        }

        public void Log(LogType logType, string tag, object message)
        {
            Entries.Add($"{logType}: {tag}: {message}");
        }

        public void LogException(Exception exception, Object context)
        {
            Entries.Add($"Exception: {exception.Message}");
        }
    }

    public static class Debug
    {
        public static Logger unityLogger { get; } = new Logger();
    }

    [AttributeUsage(AttributeTargets.Method, Inherited = false)]
    public sealed class HideInCallstackAttribute : Attribute
    {
    }

    public enum RuntimeInitializeLoadType
    {
        SubsystemRegistration = 4
    }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute
    {
        public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType loadType)
        {
        }
    }
}

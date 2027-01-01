using System.Collections.Generic;
using System.Collections.ObjectModel;
#if UNITY_6000_6_OR_NEWER
using Unity.Scripting.LifecycleManagement;
#endif

namespace LogFly
{
#if UNITY_6000_6_OR_NEWER
    [NoAutoStaticsCleanup]
#endif
    public static class LogAreas
    {
        private static readonly object s_lock = new object();
        private static readonly Dictionary<string, LogLevel> s_startLevels = new Dictionary<string, LogLevel>();
#pragma warning disable TF7100 // Area classes register only once per domain, and a reset would remove them from the registry for every later Play Mode session.
        private static volatile ReadOnlyCollection<LogArea> s_areas = new ReadOnlyCollection<LogArea>(new LogArea[0]);
#pragma warning restore TF7100

        public static IReadOnlyList<LogArea> All => s_areas;

        public static bool TryFind(string name, out LogArea area)
        {
            foreach (LogArea registeredArea in s_areas)
            {
                if (registeredArea.Name == name)
                {
                    area = registeredArea;
                    return true;
                }
            }

            area = null;
            return false;
        }

        public static LogArea Register(string name, string releaseSymbol, LogLevel defaultLevel)
        {
            lock (s_lock)
            {
                if (TryFind(name, out LogArea registeredArea))
                {
                    return registeredArea;
                }

                LogArea newArea = new LogArea(name, releaseSymbol, defaultLevel, StartLevelFor(name, defaultLevel));
                List<LogArea> areas = new List<LogArea>(s_areas) { newArea };
                s_areas = areas.AsReadOnly();
                return newArea;
            }
        }

        internal static void SetStartLevel(string name, LogLevel level)
        {
            lock (s_lock)
            {
                s_startLevels[name] = level;
                if (TryFind(name, out LogArea area))
                {
                    area.Level = level;
                }
            }
        }

        internal static void RemoveStartLevel(string name)
        {
            lock (s_lock)
            {
                s_startLevels.Remove(name);
                if (TryFind(name, out LogArea area))
                {
                    area.Level = area.DefaultLevel;
                }
            }
        }

        internal static void ResetLevelsToStartLevels()
        {
            lock (s_lock)
            {
                foreach (LogArea area in s_areas)
                {
                    area.Level = StartLevelFor(area.Name, area.DefaultLevel);
                }
            }
        }

        private static LogLevel StartLevelFor(string name, LogLevel defaultLevel)
        {
            return s_startLevels.TryGetValue(name, out LogLevel startLevel) ? startLevel : defaultLevel;
        }
    }
}

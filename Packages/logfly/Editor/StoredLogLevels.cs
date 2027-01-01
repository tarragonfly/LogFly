using System;
using System.Collections.Generic;
using System.Linq;
#if UNITY_6000_6_OR_NEWER
using Unity.Scripting.LifecycleManagement;
#endif
using UnityEditor;

namespace LogFly.Editor
{
#if UNITY_6000_6_OR_NEWER
    [NoAutoStaticsCleanup]
#endif
    internal sealed class StoredLogLevels
    {
        private const char NameSeparator = '\n';

        private static readonly char[] s_nameSeparators = { NameSeparator };

        private readonly string _levelKeyPrefix;
        private readonly string _areaNamesKey;

        public StoredLogLevels(string keyPrefix)
        {
            _levelKeyPrefix = keyPrefix + "Level.";
            _areaNamesKey = keyPrefix + "AreasWithStoredLevel";
        }

        public static StoredLogLevels ForThisProject { get; } = new StoredLogLevels("LogFly.");

        public void Set(LogArea area, LogLevel level)
        {
            HashSet<string> names = ReadAreaNames();
            if (level == area.DefaultLevel)
            {
                EditorUserSettings.SetConfigValue(_levelKeyPrefix + area.Name, string.Empty);
                names.Remove(area.Name);
                LogAreas.RemoveStartLevel(area.Name);
            }
            else
            {
                EditorUserSettings.SetConfigValue(_levelKeyPrefix + area.Name, level.ToString());
                names.Add(area.Name);
                LogAreas.SetStartLevel(area.Name, level);
            }

            WriteAreaNames(names);
        }

        public void ApplyAll()
        {
            foreach (string name in ReadAreaNames())
            {
                if (Enum.TryParse(EditorUserSettings.GetConfigValue(_levelKeyPrefix + name), out LogLevel level))
                {
                    LogAreas.SetStartLevel(name, level);
                }
            }
        }

        public void ResetAll()
        {
            HashSet<string> names = ReadAreaNames();
            foreach (string name in names)
            {
                EditorUserSettings.SetConfigValue(_levelKeyPrefix + name, string.Empty);
            }

            names.UnionWith(LogAreas.All.Select(area => area.Name));
            foreach (string name in names)
            {
                LogAreas.RemoveStartLevel(name);
            }

            EditorUserSettings.SetConfigValue(_areaNamesKey, string.Empty);
        }

        private HashSet<string> ReadAreaNames()
        {
            string storedNames = EditorUserSettings.GetConfigValue(_areaNamesKey) ?? string.Empty;
            return new HashSet<string>(storedNames
                .Split(s_nameSeparators, StringSplitOptions.RemoveEmptyEntries)
                .Select(Uri.UnescapeDataString));
        }

        private void WriteAreaNames(IEnumerable<string> names)
        {
            string storedNames = string.Join(NameSeparator.ToString(), names.Select(Uri.EscapeDataString).OrderBy(name => name, StringComparer.Ordinal));
            EditorUserSettings.SetConfigValue(_areaNamesKey, storedNames);
        }
    }
}

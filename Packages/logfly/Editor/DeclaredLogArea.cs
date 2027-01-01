using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEngine;

namespace LogFly.Editor
{
    internal readonly struct DeclaredLogArea
    {
        private const string GeneratedAreaField = "Area";

        public DeclaredLogArea(Type declaringClass, LogArea area, LogLevel defaultLevel)
        {
            DeclaringClass = declaringClass;
            Area = area;
            DefaultLevel = defaultLevel;
        }

        public Type DeclaringClass { get; }

        public LogArea Area { get; }

        public LogLevel DefaultLevel { get; }

        public static List<DeclaredLogArea> RegisterAll()
        {
            List<DeclaredLogArea> declaredAreas = new List<DeclaredLogArea>();
            foreach (Type declaringClass in TypeCache.GetTypesWithAttribute<LogAreaAttribute>().OrderBy(type => type.FullName, StringComparer.Ordinal))
            {
                try
                {
                    RuntimeHelpers.RunClassConstructor(declaringClass.TypeHandle);
                    FieldInfo areaField = declaringClass.GetField(GeneratedAreaField, BindingFlags.Static | BindingFlags.Public);
                    if (areaField?.GetValue(null) is LogArea area)
                    {
                        LogLevel defaultLevel = declaringClass.GetCustomAttribute<LogAreaAttribute>().DefaultLevel;
                        declaredAreas.Add(new DeclaredLogArea(declaringClass, area, defaultLevel));
                    }
                }
                catch (TypeInitializationException exception)
                {
                    Debug.LogException(exception);
                }
            }

            return declaredAreas;
        }

        public static Dictionary<string, DeclaredLogArea[]> WithDifferentDefaultLevels(IEnumerable<DeclaredLogArea> declaredAreas)
        {
            return declaredAreas
                .GroupBy(declaredArea => declaredArea.Area.Name)
                .Where(sameName => sameName.Select(declaredArea => declaredArea.DefaultLevel).Distinct().Count() > 1)
                .ToDictionary(sameName => sameName.Key, sameName => sameName.ToArray());
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LogFly.Editor
{
    internal sealed class LogFlyWindow : EditorWindow
    {
        private const float DefaultLevelWidth = 80f;
        private const float LevelWidth = 120f;
        private const float NameMinWidth = 60f;

        [SerializeField] private ReleaseSymbolsSection _releaseSymbols = new ReleaseSymbolsSection();
        [SerializeField] private Vector2 _scrollPosition;

        private Dictionary<string, DeclaredLogArea[]> _declarationsWithDifferentDefaults;

        [MenuItem("Window/Analysis/LogFly")]
        private static void Open()
        {
            GetWindow<LogFlyWindow>("LogFly").minSize = new Vector2(420f, 300f);
        }

        private void OnEnable()
        {
            _declarationsWithDifferentDefaults = DeclaredLogArea.WithDifferentDefaultLevels(DeclaredLogArea.RegisterAll());
        }

        private void OnInspectorUpdate()
        {
            Repaint();
        }

        private void OnGUI()
        {
            LogArea[] areas = LogAreas.All.OrderBy(area => area.Name, StringComparer.OrdinalIgnoreCase).ToArray();
            using EditorGUILayout.ScrollViewScope scrollView = new EditorGUILayout.ScrollViewScope(_scrollPosition);
            _scrollPosition = scrollView.scrollPosition;

            DrawLevels(areas);
            EditorGUILayout.Space(16f);
            _releaseSymbols.Draw(areas);
        }

        private void DrawLevels(LogArea[] areas)
        {
            EditorGUILayout.LabelField("Levels in this Editor", EditorStyles.boldLabel);
            if (areas.Length == 0)
            {
                EditorGUILayout.HelpBox("There are no log areas yet. Add [LogArea] to a static partial class.", MessageType.Info);
                return;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Area", EditorStyles.miniBoldLabel, GUILayout.MinWidth(NameMinWidth));
                EditorGUILayout.LabelField("Default", EditorStyles.miniBoldLabel, GUILayout.Width(DefaultLevelWidth));
                EditorGUILayout.LabelField("Level", EditorStyles.miniBoldLabel, GUILayout.Width(LevelWidth));
            }

            ILookup<string, LogArea> areasBySymbol = areas.ToLookup(area => area.ReleaseSymbol);
            foreach (LogArea area in areas)
            {
                DrawLevelRow(area);
                DrawWarnings(area, areasBySymbol[area.ReleaseSymbol]);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Reset to default levels"))
                {
                    StoredLogLevels.ForThisProject.ResetAll();
                }
            }
        }

        private static void DrawLevelRow(LogArea area)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(new GUIContent(area.Name, area.Name), GUILayout.MinWidth(NameMinWidth));
                EditorGUILayout.LabelField(area.DefaultLevel.ToString(), GUILayout.Width(DefaultLevelWidth));

                EditorGUI.BeginChangeCheck();
                LogLevel level = (LogLevel)EditorGUILayout.EnumPopup(area.Level, GUILayout.Width(LevelWidth));
                if (EditorGUI.EndChangeCheck())
                {
                    StoredLogLevels.ForThisProject.Set(area, level);
                }
            }
        }

        private void DrawWarnings(LogArea area, IEnumerable<LogArea> areasWithSameSymbol)
        {
            if (_declarationsWithDifferentDefaults.TryGetValue(area.Name, out DeclaredLogArea[] declaredAreas))
            {
                string declarations = string.Join(", ", declaredAreas.Select(declaredArea => $"{declaredArea.DeclaringClass.FullName} ({declaredArea.DefaultLevel})"));
                EditorGUILayout.HelpBox($"Classes give '{area.Name}' different default levels: {declarations}. The Editor uses {area.DefaultLevel}, a Player the default of the class it uses first.", MessageType.Warning);
            }

            string[] otherNames = areasWithSameSymbol.Where(other => other != area).Select(other => $"'{other.Name}'").ToArray();
            if (otherNames.Length > 0)
            {
                EditorGUILayout.HelpBox($"'{area.Name}' shares {area.ReleaseSymbol} with {string.Join(", ", otherNames)}: release builds keep or remove their calls together.", MessageType.Warning);
            }
        }
    }
}

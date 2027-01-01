using System;
using System.Collections.Generic;
using System.Linq;
#if UNITY_6000_6_OR_NEWER
using Unity.Scripting.LifecycleManagement;
#endif
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEngine;

namespace LogFly.Editor
{
    [Serializable]
    internal sealed class ReleaseSymbolsSection
    {
        private const float ToggleWidth = 110f;
        private const float NameMinWidth = 60f;
#if UNITY_6000_6_OR_NEWER
        private const string WhichBuildsKeepEveryCall = "The Editor, builds with the Managed Code Variant Instrumented, Checked or Debug, and development builds with Script Debugging keep every log call. Other development builds keep what is chosen here.";
#else
        private const string WhichBuildsKeepEveryCall = "The Editor and development builds keep every log call.";
#endif

#if UNITY_6000_6_OR_NEWER
        [NoAutoStaticsCleanup]
#endif
        private static readonly string[] s_everyAreaKeepsLabels = { "Nothing", "Errors", "Warnings and errors", "Warnings, no errors" };

        [SerializeField] private ReleaseSymbolEdits _edits = new ReleaseSymbolEdits();

        public void Draw(IReadOnlyList<LogArea> areas)
        {
            NamedBuildTarget target = ActiveBuildSettings.Target;
            BuildProfile profile = BuildProfile.GetActiveBuildProfile();
            bool profileHasPlayerSettings = ActiveBuildSettings.OverridesPlayerSettings(profile);
            string[] defines = ReadDefines(target, profileHasPlayerSettings);

            EditorGUILayout.LabelField("Release builds", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Build target", target.TargetName);
            EditorGUILayout.LabelField(WhichBuildsKeepEveryCall, EditorStyles.wordWrappedMiniLabel);
            if (profileHasPlayerSettings)
            {
                EditorGUILayout.HelpBox($"The active build profile '{profile.name}' has its own Player Settings. LogFly doesn't change build profiles: edit these symbols in the profile.", MessageType.Info);
            }

            using (new EditorGUI.DisabledScope(profileHasPlayerSettings))
            {
                DrawChoices(defines, areas);
            }

            DrawProfileDefines(profile, areas);
            DrawPendingChanges(defines, profileHasPlayerSettings);
        }

        internal void Apply()
        {
            NamedBuildTarget target = ActiveBuildSettings.Target;
            bool profileHasPlayerSettings = ActiveBuildSettings.OverridesPlayerSettings(BuildProfile.GetActiveBuildProfile());
            string[] defines = ReadDefines(target, profileHasPlayerSettings);
            if (profileHasPlayerSettings || !_edits.HasChanges(defines))
            {
                return;
            }

            PlayerSettings.SetScriptingDefineSymbols(target, _edits.DefinesToApply(defines));
            _edits.Revert();
        }

        private string[] ReadDefines(NamedBuildTarget target, bool isReadOnly)
        {
            PlayerSettings.GetScriptingDefineSymbols(target, out string[] defines);
            _edits.ReadDefines(target.TargetName, defines, isReadOnly);
            return defines;
        }

        private void DrawChoices(string[] defines, IReadOnlyList<LogArea> areas)
        {
            EditorGUI.BeginChangeCheck();
            int choice = EditorGUILayout.Popup("Every area keeps", (int)_edits.EveryAreaKeeps, s_everyAreaKeepsLabels);
            if (EditorGUI.EndChangeCheck())
            {
                _edits.EveryAreaKeeps = (EveryAreaKeeps)choice;
            }

            if (ReleaseDefines.ProfileChangesKeptByEveryArea(defines, ActiveBuildSettings.ProfileDefines, out string keptWithProfile))
            {
                EditorGUILayout.HelpBox($"With the symbols of the active build profile, every area of a release build keeps {keptWithProfile}.", MessageType.Warning);
            }

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Area", EditorStyles.miniBoldLabel, GUILayout.MinWidth(NameMinWidth));
                EditorGUILayout.LabelField("Symbol", EditorStyles.miniBoldLabel, GUILayout.MinWidth(NameMinWidth));
                EditorGUILayout.LabelField("Keep every call", EditorStyles.miniBoldLabel, GUILayout.Width(ToggleWidth));
            }

            foreach (LogArea area in areas)
            {
                DrawKeepToggle(area.Name, area.ReleaseSymbol);
            }

            string[] unknownSymbols = _edits.UnknownAreaSymbols(defines, areas);
            foreach (string symbol in unknownSymbols)
            {
                DrawKeepToggle("Unknown (no such area)", symbol);
            }
        }

        private void DrawKeepToggle(string areaName, string areaSymbol)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(new GUIContent(areaName, areaName), GUILayout.MinWidth(NameMinWidth));
                EditorGUILayout.LabelField(new GUIContent(areaSymbol, areaSymbol), GUILayout.MinWidth(NameMinWidth));

                EditorGUI.BeginChangeCheck();
                bool keepsEveryCall = EditorGUILayout.Toggle(_edits.KeepsEveryCall(areaSymbol), GUILayout.Width(ToggleWidth));
                if (EditorGUI.EndChangeCheck())
                {
                    _edits.SetKeepsEveryCall(areaSymbol, keepsEveryCall);
                }
            }
        }

        private static void DrawProfileDefines(BuildProfile profile, IReadOnlyList<LogArea> areas)
        {
            string[] profileSymbols = ReleaseDefines.LogFlySymbols(ActiveBuildSettings.ProfileDefines);
            if (profileSymbols.Length == 0)
            {
                return;
            }

            string[] unknownSymbols = ReleaseDefines.UnknownAreaSymbols(profileSymbols, areas);
            IEnumerable<string> lines = profileSymbols.Select(symbol => unknownSymbols.Contains(symbol) ? $"{symbol} (matches no area)" : symbol);
            EditorGUILayout.HelpBox($"The active build profile '{profile.name}' also defines these symbols, which builds use as well (read only here):\n{string.Join("\n", lines)}", MessageType.Info);
        }

        private void DrawPendingChanges(string[] defines, bool profileHasPlayerSettings)
        {
            bool hasChanges = !profileHasPlayerSettings && _edits.HasChanges(defines);
            EditorGUILayout.Space();
            if (hasChanges)
            {
                EditorGUILayout.HelpBox("Changes are pending. Apply writes them to Player Settings and recompiles the scripts. File > Save Project saves them to disk.", MessageType.Warning);
            }

            using (new EditorGUI.DisabledScope(!hasChanges || EditorApplication.isCompiling))
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Revert", GUILayout.Width(ToggleWidth)))
                {
                    _edits.Revert();
                }

                if (GUILayout.Button("Apply", GUILayout.Width(ToggleWidth)))
                {
                    Apply();
                }
            }
        }
    }
}

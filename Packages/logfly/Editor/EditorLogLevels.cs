using UnityEditor;

namespace LogFly.Editor
{
    internal static class EditorLogLevels
    {
        [InitializeOnLoadMethod]
        private static void RegisterAreasAndApplyStoredLevels()
        {
            DeclaredLogArea.RegisterAll();
            StoredLogLevels.ForThisProject.ApplyAll();
            EditorApplication.playModeStateChanged += ResetLevelsAfterPlayMode;
        }

        internal static void ResetLevelsAfterPlayMode(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredEditMode)
            {
                LogAreas.ResetLevelsToStartLevels();
            }
        }
    }
}

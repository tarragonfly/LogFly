using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;

namespace LogFly.Editor
{
    internal static class ActiveBuildSettings
    {
        public static NamedBuildTarget Target => TargetFor(
            BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget),
            EditorUserBuildSettings.standaloneBuildSubtarget);

        public static string[] ProfileDefines
        {
            get
            {
                BuildProfile profile = BuildProfile.GetActiveBuildProfile();
                return profile != null && profile.scriptingDefines != null ? profile.scriptingDefines : Array.Empty<string>();
            }
        }

        public static NamedBuildTarget TargetFor(BuildTargetGroup group, StandaloneBuildSubtarget subtarget)
        {
            return group == BuildTargetGroup.Standalone && subtarget == StandaloneBuildSubtarget.Server
                ? NamedBuildTarget.Server
                : NamedBuildTarget.FromBuildTargetGroup(group);
        }

        public static string ManagedCodeVariantFor(NamedBuildTarget target)
        {
#if UNITY_6000_6_OR_NEWER
            return PlayerSettings.GetManagedCodeVariant(target).ToString();
#else
            return null;
#endif
        }

        public static bool OverridesPlayerSettings(BuildProfile profile)
        {
            if (profile == null)
            {
                return false;
            }

            PropertyInfo playerSettingsProperty = typeof(BuildProfile).GetProperty("playerSettings", BindingFlags.Instance | BindingFlags.NonPublic);
            return playerSettingsProperty?.GetValue(profile) as PlayerSettings != null;
        }
    }
}

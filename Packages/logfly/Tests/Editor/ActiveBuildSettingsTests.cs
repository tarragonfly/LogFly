using System.Reflection;
using LogFly.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build.Profile;

namespace LogFly.Tests
{
    public class ActiveBuildSettingsTests
    {
        private const string ProfilePath = "Assets/LogFlyTestBuildProfile.asset";
        private const BindingFlags NonPublicMembers = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;

        private BuildProfile _profile;

        [SetUp]
        public void CreateProfile()
        {
            MethodInfo create = typeof(BuildProfile).GetMethod("CreateInstance", NonPublicMembers, null, new[] { typeof(BuildTarget), typeof(StandaloneBuildSubtarget) }, null);
            _profile = (BuildProfile)create.Invoke(null, new object[] { BuildTarget.StandaloneWindows64, StandaloneBuildSubtarget.Player });
            AssetDatabase.CreateAsset(_profile, ProfilePath);
        }

        [TearDown]
        public void DeleteProfile()
        {
            AssetDatabase.DeleteAsset(ProfilePath);
        }

        [Test]
        public void ProfileOverridesPlayerSettingsOnlyWhenItHasItsOwn()
        {
            Assert.That(ActiveBuildSettings.OverridesPlayerSettings(_profile), Is.False);

            MethodInfo addPlayerSettings = typeof(BuildProfile).GetMethod("CreatePlayerSettingsComponent", NonPublicMembers)
                ?? typeof(BuildProfile).GetMethod("CreatePlayerSettingsFromGlobal", NonPublicMembers);
            addPlayerSettings.Invoke(_profile, null);
            AssetDatabase.SaveAssets();

            Assert.That(ActiveBuildSettings.OverridesPlayerSettings(_profile), Is.True);
        }
    }
}

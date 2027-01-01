using System;
using LogFly.Editor;
using NUnit.Framework;
#if UNITY_6000_6_OR_NEWER
using Unity.Scripting.LifecycleManagement;
#endif

namespace LogFly.Tests
{
    public class ReleaseDefinesTests
    {
#if UNITY_6000_6_OR_NEWER
        [NoAutoStaticsCleanup]
#endif
        private static readonly string[] s_projectDefines = "STEAMWORKS_NET;ODIN_INSPECTOR;LOG_AREA_SAVE;UNITY_POST_PROCESSING_STACK_V2".Split(';');

        private static EveryAreaKeeps Parse(string choice)
        {
            return (EveryAreaKeeps)Enum.Parse(typeof(EveryAreaKeeps), choice);
        }

        [Test]
        public void OtherDefinesKeepTheirPlaceAndOrder()
        {
            string[] defines = ReleaseDefines.WithChoices(s_projectDefines, EveryAreaKeeps.WarningsAndErrors, new[] { "LOG_AREA_SAVE", "LOG_AREA_AUDIO" });

            Assert.That(defines, Is.EqualTo(new[] { "STEAMWORKS_NET", "ODIN_INSPECTOR", "LOG_AREA_SAVE", "UNITY_POST_PROCESSING_STACK_V2", "LOG_WARNINGS", "LOG_AREA_AUDIO" }));
        }

        [Test]
        public void SymbolsThatAreNoLongerChosenAreRemoved()
        {
            string[] defines = ReleaseDefines.WithChoices(s_projectDefines, EveryAreaKeeps.Errors, new string[0]);

            Assert.That(defines, Is.EqualTo(new[] { "STEAMWORKS_NET", "ODIN_INSPECTOR", "UNITY_POST_PROCESSING_STACK_V2" }));
        }

        [TestCase(nameof(EveryAreaKeeps.Nothing), "LOG_NO_ERRORS")]
        [TestCase(nameof(EveryAreaKeeps.Errors), "")]
        [TestCase(nameof(EveryAreaKeeps.WarningsAndErrors), "LOG_WARNINGS")]
        [TestCase(nameof(EveryAreaKeeps.WarningsWithoutErrors), "LOG_WARNINGS;LOG_NO_ERRORS")]
        public void BothLevelSymbolsBecomeTheSymbolsOfTheChoice(string choice, string expected)
        {
            string[] defines = ReleaseDefines.WithChoices(new[] { "LOG_WARNINGS", "LOG_NO_ERRORS" }, Parse(choice), new string[0]);

            Assert.That(string.Join(";", defines), Is.EqualTo(expected));
        }

        [TestCase("", nameof(EveryAreaKeeps.Errors))]
        [TestCase("LOG_WARNINGS", nameof(EveryAreaKeeps.WarningsAndErrors))]
        [TestCase("LOG_NO_ERRORS", nameof(EveryAreaKeeps.Nothing))]
        [TestCase("LOG_WARNINGS;LOG_NO_ERRORS", nameof(EveryAreaKeeps.WarningsWithoutErrors))]
        public void DefinesTellWhatEveryAreaKeeps(string defines, string expected)
        {
            Assert.That(ReleaseDefines.KeptByEveryArea(defines.Split(';')), Is.EqualTo(Parse(expected)));
        }

        [TestCase("", "LOG_NO_ERRORS", "nothing")]
        [TestCase("", "LOG_WARNINGS", "warnings and errors")]
        [TestCase("LOG_WARNINGS", "LOG_NO_ERRORS", "warnings and no errors")]
        public void ProfileSymbolChangesWhatEveryAreaKeeps(string defines, string profileDefines, string expected)
        {
            bool changes = ReleaseDefines.ProfileChangesKeptByEveryArea(defines.Split(';'), profileDefines.Split(';'), out string keptWithProfile);

            Assert.That(changes, Is.True);
            Assert.That(keptWithProfile, Is.EqualTo(expected));
        }

        [TestCase("LOG_NO_ERRORS", "LOG_NO_ERRORS")]
        [TestCase("", "LOG_AREA_SAVE")]
        [TestCase("LOG_WARNINGS", "")]
        public void ProfileWithoutAnotherLevelSymbolChangesNothingForEveryArea(string defines, string profileDefines)
        {
            Assert.That(ReleaseDefines.ProfileChangesKeptByEveryArea(defines.Split(';'), profileDefines.Split(';'), out _), Is.False);
        }

        [Test]
        public void AreaSymbolThatMatchesNoAreaIsUnknown()
        {
            LogArea area = LogAreas.Register("Release Define Test", "LOG_AREA_RELEASE_DEFINE_TEST", LogLevel.Info);

            string[] unknownSymbols = ReleaseDefines.UnknownAreaSymbols(new[] { "LOG_AREA_RELEASE_DEFINE_TEST", "LOG_AREA_RENAMED", "OTHER", "LOG_WARNINGS" }, new[] { area });

            Assert.That(unknownSymbols, Is.EqualTo(new[] { "LOG_AREA_RENAMED" }));
        }

        [Test]
        public void EmptyListGetsOnlyTheChosenSymbols()
        {
            Assert.That(ReleaseDefines.WithChoices(new string[0], EveryAreaKeeps.Errors, new string[0]), Is.Empty);
            Assert.That(
                ReleaseDefines.WithChoices(new string[0], EveryAreaKeeps.WarningsWithoutErrors, new string[0]),
                Is.EqualTo(new[] { "LOG_WARNINGS", "LOG_NO_ERRORS" }));
            Assert.That(
                ReleaseDefines.WithChoices(new string[0], EveryAreaKeeps.Nothing, new[] { "LOG_AREA_SAVE", "LOG_AREA_AUDIO", "LOG_AREA_SAVE" }),
                Is.EqualTo(new[] { "LOG_NO_ERRORS", "LOG_AREA_AUDIO", "LOG_AREA_SAVE" }));
        }

        [Test]
        public void ApplyingTheSameChoicesTwiceGivesTheSameList()
        {
            string[] keptAreaSymbols = { "LOG_AREA_AUDIO" };

            string[] once = ReleaseDefines.WithChoices(s_projectDefines, EveryAreaKeeps.Nothing, keptAreaSymbols);
            string[] twice = ReleaseDefines.WithChoices(once, EveryAreaKeeps.Nothing, keptAreaSymbols);

            Assert.That(twice, Is.EqualTo(once));
        }
    }
}

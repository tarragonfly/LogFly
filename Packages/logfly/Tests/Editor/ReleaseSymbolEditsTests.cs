using LogFly.Editor;
using NUnit.Framework;

namespace LogFly.Tests
{
    public class ReleaseSymbolEditsTests
    {
        private readonly string[] _defines = { "ODIN_INSPECTOR", "LOG_AREA_SAVE" };
        private ReleaseSymbolEdits _edits;

        [SetUp]
        public void ReadTheDefines()
        {
            _edits = new ReleaseSymbolEdits();
            _edits.ReadDefines("Standalone", _defines);
        }

        [Test]
        public void NothingIsPendingUntilAnEdit()
        {
            Assert.That(_edits.HasChanges(_defines), Is.False);
            Assert.That(_edits.KeepsEveryCall("LOG_AREA_SAVE"), Is.True);
            Assert.That(_edits.EveryAreaKeeps, Is.EqualTo(EveryAreaKeeps.Errors));
        }

        [Test]
        public void EditStaysPendingWhileTheDefinesAreReadAgain()
        {
            _edits.SetKeepsEveryCall("LOG_AREA_AUDIO", true);

            _edits.ReadDefines("Standalone", _defines);

            Assert.That(_edits.HasChanges(_defines), Is.True);
            Assert.That(_edits.DefinesToApply(_defines), Is.EqualTo(new[] { "ODIN_INSPECTOR", "LOG_AREA_SAVE", "LOG_AREA_AUDIO" }));
        }

        [Test]
        public void EditThatIsUndoneByHandLeavesNothingPending()
        {
            _edits.SetKeepsEveryCall("LOG_AREA_SAVE", false);
            _edits.SetKeepsEveryCall("LOG_AREA_SAVE", true);

            Assert.That(_edits.HasChanges(_defines), Is.False);
        }

        [Test]
        public void RevertShowsTheDefinesAgain()
        {
            _edits.EveryAreaKeeps = EveryAreaKeeps.Nothing;
            _edits.SetKeepsEveryCall("LOG_AREA_SAVE", false);

            _edits.Revert();
            _edits.ReadDefines("Standalone", _defines);

            Assert.That(_edits.HasChanges(_defines), Is.False);
            Assert.That(_edits.EveryAreaKeeps, Is.EqualTo(EveryAreaKeeps.Errors));
            Assert.That(_edits.KeepsEveryCall("LOG_AREA_SAVE"), Is.True);
        }

        [TestCase("Server", "LOG_AREA_SAVE")]
        [TestCase("Standalone", "LOG_WARNINGS")]
        public void EditIsRemovedWhenTheTargetOrItsSymbolsChange(string targetName, string symbol)
        {
            _edits.EveryAreaKeeps = EveryAreaKeeps.Nothing;
            string[] otherDefines = { symbol };

            _edits.ReadDefines(targetName, otherDefines);

            Assert.That(_edits.HasChanges(otherDefines), Is.False);
            Assert.That(_edits.EveryAreaKeeps, Is.Not.EqualTo(EveryAreaKeeps.Nothing));
        }

        [Test]
        public void EditStaysPendingWhenOnlyAnotherDefineChanges()
        {
            _edits.EveryAreaKeeps = EveryAreaKeeps.Nothing;
            string[] otherDefines = { "ODIN_INSPECTOR", "LOG_AREA_SAVE", "STEAMWORKS_NET" };

            _edits.ReadDefines("Standalone", otherDefines);

            Assert.That(_edits.DefinesToApply(otherDefines), Is.EqualTo(new[] { "ODIN_INSPECTOR", "LOG_AREA_SAVE", "STEAMWORKS_NET", "LOG_NO_ERRORS" }));
        }

        [Test]
        public void SymbolSwitchedOnForARemovedAreaIsListedAsUnknown()
        {
            LogArea save = LogAreas.Register("Release Edit Test", "LOG_AREA_SAVE", LogLevel.Info);
            _edits.SetKeepsEveryCall("LOG_AREA_RENAMED", true);

            Assert.That(_edits.UnknownAreaSymbols(_defines, new[] { save }), Is.EqualTo(new[] { "LOG_AREA_RENAMED" }));
        }

        [Test]
        public void ReadOnlyDefinesAreShownWithoutThePendingEdit()
        {
            _edits.SetKeepsEveryCall("LOG_AREA_AUDIO", true);

            _edits.ReadDefines("Standalone", _defines, isReadOnly: true);

            Assert.That(_edits.KeepsEveryCall("LOG_AREA_AUDIO"), Is.False);
            Assert.That(_edits.KeepsEveryCall("LOG_AREA_SAVE"), Is.True);
        }

        [Test]
        public void BothLevelSymbolsStayWhenOnlyAnAreaIsEdited()
        {
            string[] defines = { "LOG_WARNINGS", "LOG_NO_ERRORS" };
            _edits.ReadDefines("Standalone", defines);
            Assert.That(_edits.HasChanges(defines), Is.False);
            Assert.That(_edits.EveryAreaKeeps, Is.EqualTo(EveryAreaKeeps.WarningsWithoutErrors));

            _edits.SetKeepsEveryCall("LOG_AREA_AUDIO", true);

            Assert.That(_edits.HasChanges(defines), Is.True);
            Assert.That(_edits.DefinesToApply(defines), Is.EqualTo(new[] { "LOG_WARNINGS", "LOG_NO_ERRORS", "LOG_AREA_AUDIO" }));
        }
    }
}

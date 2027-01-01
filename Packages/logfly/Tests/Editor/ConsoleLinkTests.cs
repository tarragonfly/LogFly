using System.Text.RegularExpressions;
using LogFly.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LogFly.Tests
{
    public class ConsoleLinkTests
    {
        private const string Folder = "Assets/LogFlyConsoleLinkTests";
        private const string ScenePath = Folder + "/Level.unity";
        private const string PrefabPath = Folder + "/Enemy.prefab";

        private GameObject _door;

        [SetUp]
        public void SaveSceneWithDoor()
        {
            AssetDatabase.CreateFolder("Assets", "LogFlyConsoleLinkTests");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            _door = new GameObject("Door");
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        [TearDown]
        public void DeleteSceneAndPrefab()
        {
            Selection.activeObject = null;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            AssetDatabase.DeleteAsset(Folder);
        }

        [Test]
        public void LinkOpensTheClosedSceneAndSelectsTheObject()
        {
            GlobalObjectId linkedId = LinkedId(ConsoleLink.To(_door));
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);

            bool isSelected = ConsoleLinkOpener.TryOpenLink(linkedId, out _);

            Assert.That(isSelected, Is.True);
            Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(ScenePath));
            Assert.That(Selection.activeGameObject, Is.Not.Null);
            Assert.That(Selection.activeGameObject.name, Is.EqualTo("Door"));
        }

        [Test]
        public void LinkToAnObjectOfTheOpenSceneKeepsUnsavedChanges()
        {
            GlobalObjectId linkedId = LinkedId(ConsoleLink.To(_door));
            GameObject unsavedObject = new GameObject("Unsaved");
            EditorSceneManager.MarkSceneDirty(unsavedObject.scene);

            bool isSelected = ConsoleLinkOpener.TryOpenLink(linkedId, out _);

            Assert.That(isSelected, Is.True);
            Assert.That(unsavedObject != null, Is.True);
            Assert.That(Selection.activeObject, Is.SameAs(_door));
        }

        [Test]
        public void LinkToAComponentSelectsItsGameObject()
        {
            string link = ConsoleLink.To(_door.transform);

            Assert.That(link, Is.EqualTo(ConsoleLink.To(_door)));
        }

        [Test]
        public void LinkToAnAssetSelectsTheAsset()
        {
            SceneAsset sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);

            bool isSelected = ConsoleLinkOpener.TryOpenLink(LinkedId(ConsoleLink.To(sceneAsset)), out _);

            Assert.That(isSelected, Is.True);
            Assert.That(Selection.activeObject, Is.SameAs(sceneAsset));
        }

        [Test]
        public void LinkWrittenInPlayModeSelectsThePrefabInstanceInEditMode()
        {
            GameObject head = SavePrefabInstanceWithHead();
            GlobalObjectId editModeId = GlobalObjectId.GetGlobalObjectIdSlow(head);
            ulong playModeObjectId = (editModeId.targetObjectId ^ editModeId.targetPrefabId) & long.MaxValue;
            Assert.That(editModeId.targetPrefabId, Is.Not.Zero);
            Assert.That(GlobalObjectId.TryParse($"GlobalObjectId_V1-2-{editModeId.assetGUID}-{playModeObjectId}-0", out GlobalObjectId playModeId), Is.True);

            bool isSelected = ConsoleLinkOpener.TryOpenLink(playModeId, out _);

            Assert.That(isSelected, Is.True);
            Assert.That(Selection.activeObject, Is.SameAs(head));
        }

        [Test]
        public void LinkToADeletedObjectSelectsNothing()
        {
            GlobalObjectId linkedId = LinkedId(ConsoleLink.To(_door));
            Object.DestroyImmediate(_door);

            bool isSelected = ConsoleLinkOpener.TryOpenLink(linkedId, out string failureReason);

            Assert.That(isSelected, Is.False);
            Assert.That(failureReason, Is.EqualTo("The object isn't in Level.unity anymore"));
            Assert.That(Selection.activeObject, Is.Null);
        }

        [Test]
        public void LinkIntoADeletedSceneKeepsTheOpenScene()
        {
            GlobalObjectId linkedId = LinkedId(ConsoleLink.To(_door));
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            AssetDatabase.DeleteAsset(ScenePath);

            bool isSelected = ConsoleLinkOpener.TryOpenLink(linkedId, out string failureReason);

            Assert.That(isSelected, Is.False);
            Assert.That(failureReason, Is.EqualTo("The object's scene doesn't exist anymore"));
            Assert.That(SceneManager.GetActiveScene().path, Is.Empty);
        }

        [Test]
        public void ObjectInAnUnsavedSceneIsWrittenAsItsName()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);

            Assert.That(ConsoleLink.To(new GameObject("Window")), Is.EqualTo("Window"));
        }

        [Test]
        public void MissingObjectIsWrittenAsNull()
        {
            Object.DestroyImmediate(_door);

            Assert.That(ConsoleLink.To(_door), Is.EqualTo("null"));
            Assert.That(ConsoleLink.To(null), Is.EqualTo("null"));
        }

        private static GameObject SavePrefabInstanceWithHead()
        {
            GameObject enemy = new GameObject("Enemy");
            new GameObject("Head").transform.SetParent(enemy.transform);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(enemy, PrefabPath);
            Object.DestroyImmediate(enemy);

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            EditorSceneManager.SaveOpenScenes();
            return instance.transform.GetChild(0).gameObject;
        }

        private static GlobalObjectId LinkedId(string link)
        {
            string idText = Regex.Match(link, "logflyObject=\"(.+?)\"").Groups[1].Value;
            Assert.That(GlobalObjectId.TryParse(idText, out GlobalObjectId linkedId), Is.True, $"'{link}' has no object ID.");
            return linkedId;
        }
    }
}

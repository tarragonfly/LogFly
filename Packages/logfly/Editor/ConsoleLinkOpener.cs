using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LogFly.Editor
{
    internal static class ConsoleLinkOpener
    {
        private const int SceneObjectType = 2;
        private const ulong PlayModeIdMask = 0x7fffffffffffffff;

        [InitializeOnLoadMethod]
        private static void OpenLinksOnClick()
        {
            EditorGUI.hyperLinkClicked += OpenClickedLink;
        }

        private static void OpenClickedLink(EditorWindow window, HyperLinkClickedEventArgs click)
        {
            if (click.hyperLinkData.TryGetValue(ConsoleLink.ObjectIdAttribute, out string idText) && GlobalObjectId.TryParse(idText, out GlobalObjectId objectId))
            {
                EditorApplication.delayCall += () =>
                {
                    if (!TryOpenLink(objectId, out string failureReason) && window != null)
                    {
                        window.ShowNotification(new GUIContent(failureReason));
                    }
                };
            }
        }

        internal static bool TryOpenLink(GlobalObjectId objectId, out string failureReason)
        {
            bool isSceneObject = objectId.identifierType == SceneObjectType;
            string assetPath = AssetDatabase.GUIDToAssetPath(objectId.assetGUID);
            if (isSceneObject && !SceneManager.GetSceneByPath(assetPath).isLoaded && !TryOpenScene(assetPath, out failureReason))
            {
                return false;
            }

            Object target = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(objectId);
            if (target == null && isSceneObject)
            {
                target = FindByPlayModeId(SceneManager.GetSceneByPath(assetPath), PlayModeId(objectId));
            }

            if (target == null)
            {
                failureReason = isSceneObject ? $"The object isn't in {Path.GetFileName(assetPath)} anymore" : "The asset doesn't exist anymore";
                return false;
            }

            Selection.activeObject = target;
            EditorGUIUtility.PingObject(target);
            failureReason = null;
            return true;
        }

        private static bool TryOpenScene(string scenePath, out string failureReason)
        {
            if (!AssetDatabase.AssetPathExists(scenePath))
            {
                failureReason = "The object's scene doesn't exist anymore";
                return false;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                failureReason = $"Exit Play Mode to open {Path.GetFileName(scenePath)}";
                return false;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                failureReason = $"{Path.GetFileName(scenePath)} wasn't opened";
                return false;
            }

            EditorSceneManager.OpenScene(scenePath);
            failureReason = null;
            return true;
        }

        private static GameObject FindByPlayModeId(Scene scene, ulong playModeId)
        {
            return scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Select(transform => transform.gameObject)
                .FirstOrDefault(gameObject => PlayModeId(GlobalObjectId.GetGlobalObjectIdSlow(gameObject)) == playModeId);
        }

        private static ulong PlayModeId(GlobalObjectId objectId)
        {
            return (objectId.targetObjectId ^ objectId.targetPrefabId) & PlayModeIdMask;
        }
    }
}

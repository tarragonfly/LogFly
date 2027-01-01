#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

namespace LogFly
{
    public static class ConsoleLink
    {
#if UNITY_EDITOR
        internal const string ObjectIdAttribute = "logflyObject";
#endif

        public static string To(Object target)
        {
            if (target == null)
            {
                return "null";
            }

#if UNITY_EDITOR
            GlobalObjectId objectId = GlobalObjectId.GetGlobalObjectIdSlow(target is Component component ? component.gameObject : target);
            if (!objectId.Equals(default(GlobalObjectId)))
            {
                string color = EditorGUIUtility.isProSkin ? "#40a0ff" : "#0000ff";
                return $"<color={color}><a {ObjectIdAttribute}=\"{objectId}\">{target.name}</a></color>";
            }
#endif
            return target.name;
        }
    }
}

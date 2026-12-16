using UnityEditor;
using UnityEngine;
#if UNITY_6000_5_OR_NEWER
using ReferenceIdentity = UnityEngine.EntityId;
#else
using ReferenceIdentity = System.Int32;
#endif

namespace BoiledInspector.Editor
{
    internal static class SerializedReferenceIdentity
    {
#if UNITY_6000_5_OR_NEWER
        public static ReferenceIdentity Get(SerializedProperty property) => property.objectReferenceEntityIdValue;
        public static ReferenceIdentity Get(Object target) => target.GetEntityId();
#else
        public static ReferenceIdentity Get(SerializedProperty property) => property.objectReferenceInstanceIDValue;
        public static ReferenceIdentity Get(Object target) => target.GetInstanceID();
#endif
    }
}

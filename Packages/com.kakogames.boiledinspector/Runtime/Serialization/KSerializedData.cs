using System;
using System.Collections.Generic;
using UnityEngine;

namespace BoiledInspector
{

    [Serializable]
    public struct KSerializedData
    {
        [SerializeField] string json;
        [SerializeField] List<UnityEngine.Object> references;
        [SerializeField] int prefabFieldVersion;
        [SerializeReference] List<PrefabSerializedMember> prefabFields;

        internal const int CurrentPrefabFieldVersion = 2;
        internal readonly int PrefabFieldVersion => prefabFieldVersion;
        internal readonly List<PrefabSerializedMember> PrefabFields => prefabFields;

        internal readonly bool UsesPrefabFields => prefabFieldVersion != 0 || (prefabFields != null && prefabFields.Count != 0);
        internal readonly bool HasLegacyFields => !string.IsNullOrEmpty(json) || (references != null && references.Count != 0);

        internal void SetPrefabFields(List<PrefabSerializedMember> fields)
        {
            prefabFields = fields;
            prefabFieldVersion = CurrentPrefabFieldVersion;
        }

        public readonly string Json => json ?? string.Empty;

        public readonly IReadOnlyList<UnityEngine.Object> References => references ?? (IReadOnlyList<UnityEngine.Object>)Array.Empty<UnityEngine.Object>();

        internal readonly string RawJson => json;

        internal void Assign(string newJson, List<UnityEngine.Object> newReferences)
        {
            json = newJson;
            references ??= new List<UnityEngine.Object>(newReferences.Count);
            references.Clear();
            references.AddRange(newReferences);
        }
    }

    [Serializable]
    internal sealed class PrefabSerializedMember
    {
        [SerializeField] string name;
        [SerializeField] string schemaStamp;
        [SerializeField] string json;
        [SerializeField] List<UnityEngine.Object> references;

        public string Name => name;
        public string Json => json;
        public IReadOnlyList<UnityEngine.Object> References => references ?? (IReadOnlyList<UnityEngine.Object>)Array.Empty<UnityEngine.Object>();

        public PrefabSerializedMember(string name, string schema, string json, List<UnityEngine.Object> references)
        {
            this.name = name;
            schemaStamp = schema;
            this.json = json;
            this.references = new List<UnityEngine.Object>(references);
        }

        internal bool HasMissingReferences()
        {
            if (references == null) return false;
            foreach (var reference in references)
                if (IsMissingReference(reference)) return true;
            return false;
        }

        internal static bool IsMissingReference(UnityEngine.Object reference)
        {
            if (reference is null) return true;
#if UNITY_EDITOR

            return EditorChangeTracking.IsMainThread && reference == null;
#else
            return false;
#endif
        }

        public bool MatchesField(SavedMember member) => !string.IsNullOrEmpty(schemaStamp) &&
            string.Equals(name, member.Name) && string.Equals(schemaStamp, PrefabSchema.For(member.Field.FieldType));

        public bool Matches(string value, List<UnityEngine.Object> objects)
        {
            if (!string.Equals(json, value) || References.Count != objects.Count) return false;
            for (var i = 0; i < objects.Count; i++)
                if (!ReferenceEquals(references[i], objects[i])) return false;
            return true;
        }
    }
}

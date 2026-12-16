using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BoiledInspector.Editor
{

    [UnityEditor.FilePath("UserSettings/BoiledInspectorState.asset", UnityEditor.FilePathAttribute.Location.ProjectFolder)]
    internal sealed class BoiledInspectorState : ScriptableSingleton<BoiledInspectorState>
    {
        [SerializeField] List<string> keys = new List<string>();
        [SerializeField] List<int> values = new List<int>();

        Dictionary<string, int> lookup;
        [System.NonSerialized] bool saveQueued;

        Dictionary<string, int> Lookup
        {
            get
            {
                if (lookup != null) return lookup;
                lookup = new Dictionary<string, int>(keys.Count);
                for (var i = 0; i < keys.Count && i < values.Count; i++) lookup[keys[i]] = values[i];
                return lookup;
            }
        }

        public bool GetBool(string key, bool fallback)
        {
            return Lookup.TryGetValue(key, out var value) ? value != 0 : fallback;
        }

        public void SetBool(string key, bool value) => SetInt(key, value ? 1 : 0);

        public int GetInt(string key, int fallback)
        {
            return Lookup.TryGetValue(key, out var value) ? value : fallback;
        }

        public void SetInt(string key, int value)
        {
            if (Lookup.TryGetValue(key, out var current) && current == value) return;
            Lookup[key] = value;
            if (saveQueued) return;
            saveQueued = true;
            EditorApplication.delayCall += Flush;
        }

        void OnDisable()
        {

            if (!saveQueued) return;
            EditorApplication.delayCall -= Flush;
            Flush();
        }

        void Flush()
        {
            saveQueued = false;
            keys.Clear();
            values.Clear();
            foreach (var pair in Lookup)
            {
                keys.Add(pair.Key);
                values.Add(pair.Value);
            }

            Save(true);
        }
    }
}

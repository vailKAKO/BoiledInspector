using System.Collections.Generic;
using System.Text;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal static class SerializedDataView
    {
        public static VisualElement Create(InspectorTree tree, TypeLayout layout)
        {
            var field = layout.SerializedDataField;
            if (field == null)
            {
                var box = new InspectorMessageBox($"BoiledInspector: [ShowSerializedData] on {layout.Type.Name} finds no KSerializedData field. " +
                                      "Declare the class partial and give it a [KSerializeField] field, and BoiledInspector adds one. " +
                                      "Deriving from KSerializedMonoBehaviour or KSerializedScriptableObject, or keeping one yourself, does too.", HelpBoxMessageType.Error);

                return box;
            }

            var stateKey = layout.Type.FullName + ":SerializedData";
            var foldout = new Foldout { text = "Serialized Data", value = BoiledInspectorState.instance.GetBool(stateKey, false) };
            foldout.AddToClassList("ki-nested");
            foldout.AddToClassList("ki-serialized-data");

            var json = new TextField("JSON") { isReadOnly = true, multiline = true };
            json.AddToClassList("ki-serialized-data__json");
            json.AddToClassList(FieldLabels.AlignedClass);
            foldout.Add(json);

            var references = new Foldout { text = "References", value = true };
            references.AddToClassList("ki-nested");
            references.AddToClassList("ki-serialized-data__references");
            foldout.Add(references);

            var prefabFields = new VisualElement();
            prefabFields.AddToClassList("ki-serialized-data__prefab-fields");
            foldout.Add(prefabFields);
            var shownFields = new List<PrefabSerializedMember>();

            string shownJson = null;
            var shownReferences = new List<UnityEngine.Object>();

            void Sync()
            {
                if (!foldout.value) return;
                var data = (KSerializedData)field.GetValue(tree.Targets[0]);
                json.style.display = data.HasLegacyFields || !data.UsesPrefabFields ? DisplayStyle.Flex : DisplayStyle.None;
                references.style.display = json.style.display.value;
                prefabFields.style.display = data.UsesPrefabFields ? DisplayStyle.Flex : DisplayStyle.None;
                if (data.UsesPrefabFields) SyncPrefabFields(prefabFields, data.PrefabFields, shownFields);

                if (!string.Equals(data.Json, shownJson))
                {
                    shownJson = data.Json;
                    json.SetValueWithoutNotify(Indent(shownJson));
                }

                var referencesTitle = "References (" + data.References.Count + ")";
                if (references.text != referencesTitle) references.text = referencesTitle;
                if (SameReferences(data.References, shownReferences)) return;
                shownReferences.Clear();
                references.Clear();
                for (var i = 0; i < data.References.Count; i++)
                {
                    shownReferences.Add(data.References[i]);
                    var reference = new ObjectField(i.ToString()) { objectType = typeof(UnityEngine.Object), allowSceneObjects = true };
                    reference.AddToClassList(FieldLabels.AlignedClass);
                    reference.SetValueWithoutNotify(data.References[i]);
                    reference.SetEnabled(false);
                    references.Add(reference);
                }
            }

            foldout.RegisterValueChangedCallback(evt =>
            {
                if (evt.target != foldout) return;
                BoiledInspectorState.instance.SetBool(stateKey, evt.newValue);
                Sync();
            });
            tree.AddUpdater(foldout, Sync);
            return foldout;
        }

        static void SyncPrefabFields(VisualElement host, List<PrefabSerializedMember> fields, List<PrefabSerializedMember> shown)
        {
            var count = fields?.Count ?? 0;
            var matches = count == shown.Count;
            for (var i = 0; matches && i < count; i++) matches = ReferenceEquals(fields[i], shown[i]);
            if (matches) return;
            host.Clear();
            shown.Clear();
            for (var i = 0; i < count; i++)
            {
                var field = fields[i];
                shown.Add(field);
                if (field == null) continue;
                var row = new Foldout { text = field.Name, value = false };
                row.AddToClassList("ki-nested");
                var json = new TextField("JSON") { isReadOnly = true, multiline = true };
                json.AddToClassList(FieldLabels.AlignedClass);
                json.SetValueWithoutNotify(Indent(field.Json ?? string.Empty));
                row.Add(json);
                for (var index = 0; index < field.References.Count; index++)
                {
                    var reference = new ObjectField(index.ToString()) { objectType = typeof(UnityEngine.Object), allowSceneObjects = true };
                    reference.AddToClassList(FieldLabels.AlignedClass);
                    reference.SetValueWithoutNotify(field.References[index]);
                    reference.SetEnabled(false);
                    row.Add(reference);
                }
                host.Add(row);
            }
        }

        static bool SameReferences(IReadOnlyList<UnityEngine.Object> current, List<UnityEngine.Object> shown)
        {
            if (current.Count != shown.Count) return false;
            for (var i = 0; i < shown.Count; i++)
                if (!ReferenceEquals(current[i], shown[i])) return false;
            return true;
        }

        internal static string Indent(string json)
        {
            var builder = new StringBuilder(json.Length * 2);
            var depth = 0;
            for (var i = 0; i < json.Length; i++)
            {
                var c = json[i];
                switch (c)
                {
                    case '"':
                        i = CopyString(json, i, builder);
                        break;
                    case '{':
                    case '[':
                        var close = c == '{' ? '}' : ']';
                        if (i + 1 < json.Length && json[i + 1] == close)
                        {
                            builder.Append(c).Append(close);
                            i++;
                            break;
                        }

                        var flatEnd = c == '[' ? FlatArrayEnd(json, i) : -1;
                        if (flatEnd > 0)
                        {
                            for (; i <= flatEnd; i++)
                            {
                                if (json[i] == '"') i = CopyString(json, i, builder);
                                else builder.Append(json[i] == ',' ? ", " : json[i].ToString());
                            }

                            i--;
                            break;
                        }

                        builder.Append(c);
                        NewLine(builder, ++depth);
                        break;
                    case '}':
                    case ']':
                        NewLine(builder, --depth);
                        builder.Append(c);
                        break;
                    case ',':
                        builder.Append(c);
                        NewLine(builder, depth);
                        break;
                    case ':':
                        builder.Append(": ");
                        break;
                    default:
                        builder.Append(c);
                        break;
                }
            }

            return builder.ToString();
        }

        static void NewLine(StringBuilder builder, int depth)
        {
            builder.Append('\n');
            builder.Append(' ', depth * 2);
        }

        static int CopyString(string json, int start, StringBuilder builder)
        {
            builder.Append('"');
            for (var i = start + 1; i < json.Length; i++)
            {
                var c = json[i];
                builder.Append(c);
                if (c == '\\' && i + 1 < json.Length) builder.Append(json[++i]);
                else if (c == '"') return i;
            }

            return json.Length - 1;
        }

        static int FlatArrayEnd(string json, int start)
        {
            for (var i = start + 1; i < json.Length; i++)
            {
                switch (json[i])
                {
                    case '"':
                        for (i++; i < json.Length && json[i] != '"'; i++)
                            if (json[i] == '\\') i++;
                        break;
                    case '[':
                    case '{':
                        return -1;
                    case ']':
                        return i;
                }
            }

            return -1;
        }
    }
}

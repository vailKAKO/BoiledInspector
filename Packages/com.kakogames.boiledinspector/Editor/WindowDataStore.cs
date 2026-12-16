using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace BoiledInspector.Editor
{
    internal static class WindowDataStore
    {
        [Serializable]
        internal sealed class Document
        {
            public int version = 1;
            public string windowType;
            public string data;
            public List<FieldSchema> fields = new List<FieldSchema>();
        }

        [Serializable]
        internal sealed class FieldSchema
        {
            public string name;
            public string type;
        }

        internal static string Capture(KEditorWindow window)
        {
            var values = WindowDataJson.ReadObject(EditorJsonUtility.ToJson(window));
            if (values.Count == 1 && values.TryGetValue("MonoBehaviour", out var body)) values = WindowDataJson.ReadObject(body);
            var selected = new Dictionary<string, string>(StringComparer.Ordinal);
            var document = new Document { windowType = window.GetType().FullName };
            foreach (var field in TypeLayout.Get(window.GetType()).WindowDataFields)
            {
                if (!values.TryGetValue(field.Name, out var value)) continue;
                selected.Add(field.Name, value);
                document.fields.Add(new FieldSchema { name = field.Name, type = field.FieldType.FullName });
            }

            if (values.TryGetValue("references", out var references)) selected.Add("references", references);
            document.data = WindowDataJson.WriteObject(selected);
            return JsonUtility.ToJson(document, true);
        }

        internal static void Restore(KEditorWindow window, string json)
        {
            WindowDataJson.ReadObject(json);
            var document = JsonUtility.FromJson<Document>(json);
            if (document.version != 1 || document.windowType != window.GetType().FullName || document.data == null || document.fields == null)
                throw new FormatException("Unrecognized window data format.");
            var values = WindowDataJson.ReadObject(document.data);
            var fieldTypes = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var schema in document.fields)
            {
                if (schema == null || string.IsNullOrEmpty(schema.name) || string.IsNullOrEmpty(schema.type) ||
                    fieldTypes.ContainsKey(schema.name)) throw new FormatException("Invalid field schema.");
                fieldTypes.Add(schema.name, schema.type);
            }

            var selected = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var field in TypeLayout.Get(window.GetType()).WindowDataFields)
            {
                var hasType = fieldTypes.TryGetValue(field.Name, out var type);
                var hasValue = values.TryGetValue(field.Name, out var value);

                if (!hasType && !hasValue) continue;
                if (!hasType) throw new FormatException("Missing field schema: " + field.Name);
                if (type != field.FieldType.FullName) throw new FormatException("The saved field type has changed: " + field.Name);
                if (!hasValue) throw new FormatException("Missing field: " + field.Name);
                selected.Add(field.Name, value);
            }
            if (values.TryGetValue("references", out var references)) selected.Add("references", references);
            var current = WindowDataJson.ReadObject(EditorJsonUtility.ToJson(window));
            var wrapped = current.Count == 1 && current.ContainsKey("MonoBehaviour");
            var original = JsonUtility.FromJson<Document>(Capture(window)).data;
            try
            {
                EditorJsonUtility.FromJsonOverwrite(Wrap(WindowDataJson.WriteObject(selected), wrapped), window);
            }
            catch
            {
                EditorJsonUtility.FromJsonOverwrite(Wrap(original, wrapped), window);
                throw;
            }
        }

        static string Wrap(string data, bool wrapped) => wrapped ? "{\"MonoBehaviour\":" + data + "}" : data;

        static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, true);

        internal static string Read(string path)
        {

            try
            {
                var bytes = File.ReadAllBytes(path);
                var offset = bytes.Length >= 3 && bytes[0] == 0xef && bytes[1] == 0xbb && bytes[2] == 0xbf ? 3 : 0;
                return StrictUtf8.GetString(bytes, offset, bytes.Length - offset);
            }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
        }

        internal static bool TryWrite(string path, string expected, string json)
        {
            string current;
            try { current = Read(path); }
            catch (DecoderFallbackException) { return false; }
            if (string.Equals(current, json, StringComparison.Ordinal)) return true;
            if (!string.Equals(current, expected, StringComparison.Ordinal)) return false;
            Write(path, json);
            return true;
        }

        internal static void Write(string path, string json)
        {
            path = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporary, json);
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }
    }
}

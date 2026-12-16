using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine.UIElements;
using UnityEditor;

namespace BoiledInspector.Editor
{

    internal static class PropertyPaths
    {
        public static bool TryResolve(SerializedProperty property, out MemberLayout layout, out object owner, out object value, out int index,
            List<object> containers = null)
        {
            layout = null;
            owner = null;
            index = -1;
            value = property.serializedObject.targetObject;

            var path = property.propertyPath.Replace(".Array.data[", "[");
            foreach (var segment in path.Split('.'))
            {
                if (value == null) return false;
                var bracket = segment.IndexOf('[');
                var name = bracket < 0 ? segment : segment.Substring(0, bracket);

                owner = value;

                if (containers != null && !owner.GetType().IsValueType) containers.Add(owner);
                layout = null;
                foreach (var member in TypeLayout.Get(owner.GetType()).Members)
                {
                    if (member.Kind != MemberKind.Field || member.Name != name) continue;
                    layout = member;
                    break;
                }

                if (layout == null) return false;
                value = ((FieldInfo)layout.Member).GetValue(owner);
                index = -1;
                if (bracket < 0) continue;

                if (!int.TryParse(segment.Substring(bracket + 1, segment.Length - bracket - 2), out index)) return false;
                if (!(value is IList list) || index < 0 || index >= list.Count) return false;
                containers?.Add(list);
                value = list[index];
            }

            return layout != null;
        }
    }

    internal sealed class PropertyLocation
    {
        readonly List<object> owners = new List<object>();
        readonly string rowPath;
        readonly string listPath;
        uint rowHash;
        int size;

        public PropertyLocation(string path)
        {
            var at = path.IndexOf(".Array.data[", System.StringComparison.Ordinal);
            if (at < 0) return;
            listPath = path.Substring(0, at);
            rowPath = path.Substring(0, path.IndexOf(']', at) + 1);
        }

        public bool Check(SerializedProperty current, bool capture, bool includeValue = false)
        {
            var chain = capture ? owners : new List<object>();
            if (capture) chain.Clear();
            if (current == null || !PropertyPaths.TryResolve(current, out _, out _, out var value, out _, chain)) return false;
            if (includeValue && value != null && !(value is string) && !value.GetType().IsValueType) chain.Add(value);
            if (!capture)
            {
                if (owners.Count != chain.Count) return false;
                for (var i = 0; i < chain.Count; i++)
                    if (!ReferenceEquals(owners[i], chain[i])) return false;
            }
            if (listPath == null) return true;
            using var list = current.serializedObject.FindProperty(listPath);
            using var row = current.serializedObject.FindProperty(rowPath);
            if (list == null || row == null || !list.isArray) return false;
            if (!capture) return list.arraySize == size && row.contentHash == rowHash;
            size = list.arraySize;
            rowHash = row.contentHash;
            return true;
        }
    }

    internal sealed class PropertyMenuTarget
    {
        readonly SerializedObject source;
        readonly UnityEngine.Object target;
        readonly string path;
        readonly SerializedPropertyType type;
        readonly uint value;
        readonly PropertyLocation location;

        PropertyMenuTarget(SerializedProperty property, PropertyLocation location)
        {
            source = property.serializedObject;
            target = source.targetObject;
            path = property.propertyPath;
            type = property.propertyType;
            value = property.contentHash;
            this.location = location;
        }

        public static PropertyMenuTarget Capture(SerializedProperty property)
        {
            var source = property.serializedObject;
            if (source.isEditingMultipleObjects || source.hasModifiedProperties || !property.editable) return null;
            var location = new PropertyLocation(property.propertyPath);
            return location.Check(property, true, includeValue: true) ? new PropertyMenuTarget(property, location) : null;
        }

        public static bool Ready(SerializedObject stream)
        {
            try { return stream.targetObject != null && !stream.hasModifiedProperties; }
            catch (System.Exception e) when (e is System.NullReferenceException || e is System.ArgumentNullException ||
                                             e is System.ObjectDisposedException) { return false; }
        }

        public SerializedProperty Reopen()
        {
            if (target == null || !Ready(source) || source.targetObject != target) return null;
            source.Update();
            var field = source.FindProperty(path);
            if (field != null && field.editable && field.propertyType == type && field.contentHash == value &&
                location.Check(field, false, includeValue: true)) return field;
            field?.Dispose();
            return null;
        }
    }

    internal static class CustomContextMenus
    {

        sealed class MenuOrigin
        {
            WeakReference<VisualElement> input;
            object token;

            public bool IsCurrent => input == null ||
                input.TryGetTarget(out var field) && field.panel != null &&
                Displays.TryGetValue(field, out var current) && ReferenceEquals(token, current);

            public void Set(VisualElement field)
            {
                input = new WeakReference<VisualElement>(field);
                token = Displays.GetValue(field, TrackDisplay);
            }
        }

        static readonly ConditionalWeakTable<GenericMenu, MenuOrigin> Origins = new ConditionalWeakTable<GenericMenu, MenuOrigin>();
        static readonly ConditionalWeakTable<VisualElement, object> Displays = new ConditionalWeakTable<VisualElement, object>();

        static object TrackDisplay(VisualElement field)
        {
            field.RegisterCallback<DetachFromPanelEvent>(DisplayEnded);
            return new object();
        }

        static void DisplayEnded(DetachFromPanelEvent evt)
        {
            if (!(evt.currentTarget is VisualElement field) || !ReferenceEquals(field, evt.target)) return;
            Displays.Remove(field);
            field.UnregisterCallback<DetachFromPanelEvent>(DisplayEnded);
        }

        internal static void WithDisplay(GenericMenu menu, VisualElement field)
        {
            if (Origins.TryGetValue(menu, out var origin)) origin.Set(field);
        }

        [InitializeOnLoadMethod]
        static void Register()
        {
            EditorApplication.contextualPropertyMenu += OnMenu;
        }

        static void OnMenu(GenericMenu menu, SerializedProperty property)
        {
            if (!PropertyPaths.TryResolve(property, out var layout, out var owner, out var value, out var index)) return;

            foreach (var attribute in layout.Attributes)
            {
                if (!(attribute is CustomContextMenuAttribute custom)) continue;
                var resolver = Expressions.Resolver.Get(custom.Action, owner.GetType(), layout.ValueType);
                if (!resolver.IsValid)
                {
                    menu.AddDisabledItem(new UnityEngine.GUIContent(custom.MenuItem + " (" + resolver.Error + ")"));
                    continue;
                }

                var target = property.serializedObject.targetObject;
                var selection = PropertyMenuTarget.Capture(property);
                if (selection == null)
                {
                    menu.AddDisabledItem(new UnityEngine.GUIContent(custom.MenuItem));
                    continue;
                }
                var origin = Origins.GetValue(menu, static _ => new MenuOrigin());
                var capturedOwner = owner;
                var capturedValue = value;
                var capturedIndex = index;
                menu.AddItem(new UnityEngine.GUIContent(custom.MenuItem), false, () =>
                {
                    if (!origin.IsCurrent) return;
                    using var current = selection.Reopen();
                    if (current == null || !origin.IsCurrent) return;
                    Undo.RecordObject(target, custom.MenuItem);
                    resolver.Invoke(capturedOwner, capturedValue, target, capturedIndex);
                    EditorUtility.SetDirty(target);
                });
            }
        }
    }
}

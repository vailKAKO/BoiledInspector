using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{
    internal enum LabelMode
    {

        Aligned,

        Fixed,

        Column,

        Follow,
    }

    internal sealed class ColumnLabels
    {
        readonly List<Action<float>> labels = new List<Action<float>>();
        VisualElement column;

        public bool HasLabels => labels.Count > 0;

        public void Add(Action<float> setWidth)
        {
            labels.Add(setWidth);
            if (column != null) Apply();
        }

        public void Attach(VisualElement columnElement)
        {
            column = columnElement;
            column.RegisterCallback<GeometryChangedEvent>(_ => Apply());
            Apply();
        }

        void Apply()
        {
            var width = column.resolvedStyle.width;
            if (float.IsNaN(width) || width <= 0f) return;

            var labelWidth = (float)Math.Round(Math.Max(width * 0.45f - 40f, 24f));
            foreach (var setWidth in labels) setWidth(labelWidth);
        }
    }

    internal struct BuildScope
    {
        public InspectorTree Tree;

        public ValueNode Owner;

        public Type OwnerType;

        public ValueNode PrefabWriteOwner;
        public Type PrefabWriteOwnerType;
        public FieldInfo PrefabWriteField;

        public SerializedProperty Parent;

        public ReferenceField ParentReference;

        public LabelMode LabelMode;
        public float LabelWidth;
        public ColumnLabels Column;
        public VisualElement LabelReference;

        public int ListIndex;

        public bool HideLabels;
        public bool GuardDelayedIntegers;
        public int TableDisplayStamp;
        public string GuardedTableColumnName;

        public bool IsReflected;

        public ReflectedCollections.RowGuard ReflectedRow;

        public MemberContext NullableParent;

        public bool IsButtonArgument;

        public SerializedProperty Find(string name)
        {
            if (IsReflected) return null;
            return Parent == null ? Tree.SerializedObject.FindProperty(name) : Parent.FindPropertyRelative(name);
        }

        public string StateKey(string suffix)
        {
            return OwnerType.FullName + ":" + suffix;
        }
    }
}

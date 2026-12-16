using System;
using System.Collections;
using System.Reflection;

namespace BoiledInspector.Editor
{

    internal abstract class ValueNode
    {

        public abstract Type Type { get; }

        public abstract object Get(int targetIndex);

        public abstract void Set(int targetIndex, object value);

        public virtual bool CanWrite => false;

        public virtual bool AllowsChildWrites => true;

        public virtual bool WritesToTargets => true;
    }

    internal sealed class RootValueNode : ValueNode
    {
        readonly InspectorTree tree;

        public RootValueNode(InspectorTree tree) => this.tree = tree;

        public override Type Type => tree.TargetType;

        public override object Get(int targetIndex) => tree.Targets != null && targetIndex < tree.Targets.Length ? tree.Targets[targetIndex] : tree.DirectTarget;

        public override void Set(int targetIndex, object value)
        {
        }
    }

    internal sealed class ArgumentValueNode : ValueNode
    {
        readonly object[] arguments;
        readonly int index;

        public ArgumentValueNode(Type type, object[] arguments, int index)
        {
            Type = type;
            this.arguments = arguments;
            this.index = index;
        }

        public override Type Type { get; }
        public override bool CanWrite => true;

        public override bool WritesToTargets => false;

        public override object Get(int targetIndex) => arguments[index];
        public override void Set(int targetIndex, object value) => arguments[index] = value;
    }

    internal sealed class MemberValueNode : ValueNode
    {
        readonly ValueNode owner;
        readonly FieldInfo field;
        readonly PropertyInfo property;

        public MemberValueNode(ValueNode owner, MemberInfo member)
        {
            this.owner = owner;
            field = member as FieldInfo;
            property = member as PropertyInfo;
        }

        public override Type Type => field != null ? field.FieldType : property.PropertyType;

        public override bool CanWrite =>
            AllowsChildWrites &&
            (field != null ? !field.IsInitOnly && !field.IsLiteral : property.GetSetMethod(true) != null) &&
            (IsStatic || !owner.Type.IsValueType || owner is RootValueNode || owner.CanWrite);

        public override bool AllowsChildWrites => owner.AllowsChildWrites &&
            !(field != null && field.IsInitOnly && field.IsDefined(typeof(KSerializeFieldAttribute), false));

        public override bool WritesToTargets => owner.WritesToTargets;

        bool IsStatic => field != null ? field.IsStatic : property.GetGetMethod(true).IsStatic;

        public override object Get(int targetIndex)
        {
            var instance = IsStatic ? null : owner.Get(targetIndex);
            if (instance == null && !IsStatic) return null;
            return field != null ? field.GetValue(instance) : property.GetValue(instance);
        }

        public override void Set(int targetIndex, object value)
        {
            if (!AllowsChildWrites) return;
            var instance = IsStatic ? null : owner.Get(targetIndex);
            if (instance == null && !IsStatic) return;
            if (field != null) field.SetValue(instance, value);
            else property.SetValue(instance, value);

            if (!IsStatic && owner.Type.IsValueType) owner.Set(targetIndex, instance);
        }
    }

    internal sealed class ElementValueNode : ValueNode
    {
        readonly ValueNode list;
        readonly int index;

        public ElementValueNode(ValueNode list, Type elementType, int index)
        {
            this.list = list;
            Type = elementType;
            this.index = index;
        }

        public override Type Type { get; }

        public override object Get(int targetIndex)
        {
            return list.Get(targetIndex) is IList items && index < items.Count ? items[index] : null;
        }

        public override void Set(int targetIndex, object value)
        {
            if (AllowsChildWrites && list.Get(targetIndex) is IList items && index < items.Count) items[index] = value;
        }

        public override bool CanWrite => AllowsChildWrites && list.Get(0) is IList items && !items.IsReadOnly;

        public override bool AllowsChildWrites => list.AllowsChildWrites;

        public override bool WritesToTargets => list.WritesToTargets;
    }

    internal sealed class DictionaryValueNode : ValueNode
    {
        readonly ValueNode dictionary;
        readonly object key;

        public DictionaryValueNode(ValueNode dictionary, Type valueType, object key)
        {
            this.dictionary = dictionary;
            Type = valueType;
            this.key = key;
        }

        public override Type Type { get; }

        public override object Get(int targetIndex)
        {
            return dictionary.Get(targetIndex) is IDictionary entries && entries.Contains(key) ? entries[key] : null;
        }

        public override void Set(int targetIndex, object value)
        {
            if (AllowsChildWrites && dictionary.Get(targetIndex) is IDictionary entries && entries.Contains(key)) entries[key] = value;
        }

        public override bool CanWrite => AllowsChildWrites && dictionary.Get(0) is IDictionary entries && !entries.IsReadOnly;

        public override bool AllowsChildWrites => dictionary.AllowsChildWrites;

        public override bool WritesToTargets => dictionary.WritesToTargets;
    }
}

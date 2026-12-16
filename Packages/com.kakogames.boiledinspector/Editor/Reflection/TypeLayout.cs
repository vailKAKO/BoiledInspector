using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace BoiledInspector.Editor
{
    internal enum MemberKind
    {
        Field,
        Property,
        Method,
    }

    internal sealed class MemberLayout
    {
        public readonly MemberInfo Member;
        public readonly MemberKind Kind;
        public readonly Type ValueType;
        public readonly Attribute[] Attributes;
        public readonly float Order;
        public readonly int TupleArity;
        public readonly bool TupleSingleRow;
        public readonly bool DrawWithUnity;
        public readonly ExtensionBinding[] DrawerBindings;
        public readonly ExtensionBinding[] DecoratorBindings;
        public readonly ButtonParameterLayout[] ButtonParameters;

        public readonly bool IsKSerialized;

        public readonly bool IsLostWithoutSavingCode;

        static bool NotSavedByUnity(FieldInfo field)
        {
            if (field.IsNotSerialized) return true;
            if (field.IsDefined(typeof(SerializeReference), false)) return false;
            if (!field.IsPublic && !field.IsDefined(typeof(SerializeField), false)) return true;
            var type = field.FieldType;
            Type item = null;
            if (type.IsArray)
            {
                if (type.GetArrayRank() != 1) return true;
                item = type.GetElementType();
            }
            else if (IsList(type))
            {
                item = type.GetGenericArguments()[0];
            }

            if (item == null) return CannotSerializeItem(type);
            return item.IsArray || IsList(item) || CannotSerializeItem(item);
        }

        static bool IsList(Type type) => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>);

        static bool CannotSerializeItem(Type type)
        {
            if (type.IsGenericParameter) return false;
            if (type.IsInterface || type == typeof(object) || typeof(Delegate).IsAssignableFrom(type)) return true;
            if (type.IsGenericType)
            {
                var definition = type.GetGenericTypeDefinition();
                if (definition == typeof(Dictionary<,>) || definition == typeof(HashSet<>) || definition == typeof(Nullable<>)) return true;
                if (definition.Namespace == "System" && (definition.Name.StartsWith("ValueTuple`", StringComparison.Ordinal) || definition.Name.StartsWith("Tuple`", StringComparison.Ordinal))) return true;
            }

            return type.IsClass && type.IsAbstract && !typeof(UnityEngine.Object).IsAssignableFrom(type);
        }

        public MemberLayout(MemberInfo member, MemberKind kind, Type valueType, Attribute[] attributes)
        {
            Member = member;
            Kind = kind;
            ValueType = valueType;

            if (kind == MemberKind.Field)
                foreach (var attribute in attributes)
                    if (attribute is KSerializeFieldAttribute) IsKSerialized = true;
            IsLostWithoutSavingCode = IsKSerialized && !((FieldInfo)member).IsInitOnly && NotSavedByUnity((FieldInfo)member);
            TupleArity = TypeLayout.GetTupleArity(valueType);
            TupleSingleRow = TupleArity != 0 && TypeLayout.IsSingleRowTuple(valueType);
            if (Array.Exists(attributes, attribute => attribute is DrawWithUnityAttribute))
            {
                var unityAttributes = new List<Attribute>();
                foreach (var attribute in attributes)
                    if (attribute is DrawWithUnityAttribute || !(attribute is BoiledInspectorAttribute)) unityAttributes.Add(attribute);
                attributes = unityAttributes.ToArray();
            }
            Attributes = attributes;
            DrawWithUnity = Has<DrawWithUnityAttribute>();
            DrawerBindings = DrawWithUnity ? Array.Empty<ExtensionBinding>() : ExtensionRegistry.BindDrawers(attributes);
            DecoratorBindings = DrawWithUnity ? Array.Empty<ExtensionBinding>() : ExtensionRegistry.BindDecorators(attributes);
            Order = Get<PropertyOrderAttribute>()?.Order ?? 0f;
            if (kind == MemberKind.Method && valueType == null && Has<ButtonAttribute>())
            {
                var parameters = ((MethodInfo)member).GetParameters();
                ButtonParameters = new ButtonParameterLayout[parameters.Length];
                for (var i = 0; i < parameters.Length; i++) ButtonParameters[i] = new ButtonParameterLayout(parameters[i]);
            }
        }

        public string Name => Member.Name;

        public bool IsStatic
        {
            get
            {
                switch (Member)
                {
                    case FieldInfo field: return field.IsStatic;
                    case PropertyInfo property: return (property.GetGetMethod(true) ?? property.GetSetMethod(true)).IsStatic;
                    case MethodInfo method: return method.IsStatic;
                    default: return false;
                }
            }
        }

        public T Get<T>() where T : Attribute
        {
            foreach (var attribute in Attributes)
                if (attribute is T match) return match;
            return null;
        }

        public T GetLast<T>() where T : Attribute
        {
            for (var i = Attributes.Length - 1; i >= 0; i--)
                if (Attributes[i] is T match) return match;
            return null;
        }

        public bool Has<T>() where T : Attribute => Get<T>() != null;
    }

    internal abstract class LayoutNode
    {
        public float Order;
        public int Sequence;
    }

    internal sealed class MemberNode : LayoutNode
    {
        public readonly MemberLayout Member;

        public MemberNode(MemberLayout member) => Member = member;
    }

    internal sealed class GroupNode : LayoutNode
    {
        public readonly string Path;
        public readonly List<LayoutNode> Children = new List<LayoutNode>();

        public PropertyGroupAttribute Definition;

        public string TabName;

        public readonly Dictionary<LayoutNode, PropertyGroupAttribute> ChildSettings = new Dictionary<LayoutNode, PropertyGroupAttribute>();

        public GroupNode(string path) => Path = path;

        public string Name
        {
            get
            {
                var index = Path.LastIndexOf('/');
                return index < 0 ? Path : Path.Substring(index + 1);
            }
        }
    }

    internal sealed partial class TypeLayout
    {
        const BindingFlags Declared = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        static readonly Dictionary<Type, TypeLayout> Cache = new Dictionary<Type, TypeLayout>();

        static readonly HashSet<FieldInfo> WarnedFields = new HashSet<FieldInfo>();
        static readonly Dictionary<Type, int> TupleArities = new Dictionary<Type, int>();
        static readonly Dictionary<Type, bool> TupleSingleRows = new Dictionary<Type, bool>();
        static readonly Dictionary<Type, Attribute[]> TypeAttributeCache = new Dictionary<Type, Attribute[]>();
        static readonly Dictionary<Type, ArgumentValueType> ArgumentTypes = new Dictionary<Type, ArgumentValueType>();

        public static ArgumentValueType GetArgumentType(Type type)
        {
            if (ArgumentTypes.TryGetValue(type, out var cached)) return cached;
            cached = new ArgumentValueType(type);
            ArgumentTypes[type] = cached;
            return cached;
        }

        public static int GetTupleArity(Type type)
        {
            if (type == null) return 0;
            if (TupleArities.TryGetValue(type, out var arity)) return arity;
            if (type.IsGenericType)
            {
                var definition = type.GetGenericTypeDefinition();
                if (definition == typeof(SerializableTuple<,>)) arity = 2;
                else if (definition == typeof(SerializableTuple<,,>)) arity = 3;
            }
            TupleArities[type] = arity;
            return arity;
        }

        public static bool IsSingleRowTuple(Type type)
        {
            if (TupleSingleRows.TryGetValue(type, out var singleRow)) return singleRow;
            singleRow = true;
            foreach (var itemType in type.GetGenericArguments())
            {
                if (IsSingleRowTupleItem(itemType)) continue;
                singleRow = false;
                break;
            }
            TupleSingleRows[type] = singleRow;
            return singleRow;
        }

        static bool IsSingleRowTupleItem(Type type)
        {
            return type.IsPrimitive || type.IsEnum || type == typeof(string) ||
                   typeof(UnityEngine.Object).IsAssignableFrom(type) ||
                   type == typeof(Vector2) || type == typeof(Vector3) || type == typeof(Vector4) ||
                   type == typeof(Vector2Int) || type == typeof(Vector3Int) ||
                   type == typeof(Color) || type == typeof(Color32) ||
                   type == typeof(Rect) || type == typeof(RectInt) || type == typeof(Quaternion) ||
                   type == typeof(LayerMask) || type == typeof(AnimationCurve) || type == typeof(Gradient) ||
                   type == typeof(Hash128);
        }

        public readonly Type Type;
        public readonly MemberLayout[] Members;
        public readonly MethodInfo[] DestroyMethods;
        public readonly MethodInfo[] DisableMethods;
        public readonly bool DrawWithUnity;
        public readonly List<LayoutNode> Root = new List<LayoutNode>();

        public readonly Attribute[] TypeAttributes;

        public readonly FieldInfo SerializedDataField;

        public readonly bool SavesKSerializedFields;

        string kSerializationAdvice;

        internal string KSerializationAdvice => kSerializationAdvice ??= AdviceFor(Type);

        FieldInfo[] windowDataFields;

        internal FieldInfo[] WindowDataFields
        {
            get
            {
                if (windowDataFields != null) return windowDataFields;
                var fields = new List<FieldInfo>();
                foreach (var member in Members)
                {
                    if (!(member.Member is FieldInfo field) || !IsSerializedCandidate(field)) continue;
                    if (field.DeclaringType == typeof(KEditorWindow) || !typeof(KEditorWindow).IsAssignableFrom(field.DeclaringType)) continue;
                    fields.Add(field);
                }
                return windowDataFields = fields.ToArray();
            }
        }

        readonly bool usesSelf;
        bool? usesDeep;

        public static TypeLayout Get(Type type)
        {
            if (Cache.TryGetValue(type, out var layout)) return layout;
            layout = new TypeLayout(type);
            Cache[type] = layout;
            return layout;
        }

        TypeLayout(Type type)
        {
            Type = type;

            var processors = new List<AttributeProcessor>();
            AttributeProcessorRegistry.Collect(type, processors);

            TypeAttributes = GetTypeAttributes(type);
            DrawWithUnity = GetTypeAttribute<DrawWithUnityAttribute>() != null;

            var members = new List<MemberLayout>();
            var methods = new List<MemberLayout>();
            var chain = new List<Type>();
            for (var current = type; current != null && !IsUnityBase(current); current = current.BaseType) chain.Add(current);

            var usesAttributes = TypeAttributes.Length > 0 || processors.Count > 0;
            for (var i = chain.Count - 1; i >= 0; i--)
            {
                var current = chain[i];

                var fields = current.GetFields(Declared);

                Array.Sort(fields, static (a, b) => a.MetadataToken.CompareTo(b.MetadataToken));
                foreach (var field in fields)
                {
                    if (field.FieldType == typeof(KSerializedData))
                    {
                        SerializedDataField ??= field;
                        continue;
                    }

                    var attributes = CollectAttributes(type, field, processors, out var hasOwn);
                    if (!IsSerializedCandidate(field) && !Has<ShowInInspectorAttribute>(attributes) && !Has<ToggleAttribute>(attributes) && !Has<KSerializeFieldAttribute>(attributes)) continue;
                    if (Has<KSerializeFieldAttribute>(attributes) && WarnedFields.Add(field))
                    {
                        var warning = DoubleSerializationWarning(field);
                        if (warning != null) Debug.LogWarning(warning);
                    }
                    usesAttributes |= hasOwn;
                    members.Add(new MemberLayout(field, MemberKind.Field, field.FieldType, WithTypeAttributes(attributes, field.FieldType)));
                }

                var properties = current.GetProperties(Declared);
                Array.Sort(properties, static (a, b) => a.MetadataToken.CompareTo(b.MetadataToken));
                foreach (var property in properties)
                {
                    if (property.GetIndexParameters().Length > 0 || property.GetGetMethod(true) == null) continue;
                    var attributes = CollectAttributes(type, property, processors, out var hasOwn);
                    if (!hasOwn) continue;
                    usesAttributes = true;
                    members.Add(new MemberLayout(property, MemberKind.Property, property.PropertyType, WithTypeAttributes(attributes, property.PropertyType)));
                }

                var declaredMethods = current.GetMethods(Declared);
                Array.Sort(declaredMethods, static (a, b) => a.MetadataToken.CompareTo(b.MetadataToken));
                foreach (var method in declaredMethods)
                {
                    if (method.IsSpecialName) continue;
                    var attributes = CollectAttributes(type, method, processors, out var hasOwn);
                    if (!hasOwn) continue;
                    usesAttributes = true;
                    AddImplicitButton(attributes);
                    methods.Add(new MemberLayout(method, MemberKind.Method, null, attributes.ToArray()));
                }
            }

            members.AddRange(methods);
            Members = members.ToArray();
            var destroyMethods = new List<MethodInfo>();
            var disableMethods = new List<MethodInfo>();
            foreach (var member in methods)
            {
                if (member.Has<OnInspectorDestroyAttribute>()) destroyMethods.Add((MethodInfo)member.Member);
                if (member.Has<OnInspectorDisableAttribute>()) disableMethods.Add((MethodInfo)member.Member);
            }
            DestroyMethods = destroyMethods.ToArray();
            DisableMethods = disableMethods.ToArray();
            usesSelf = usesAttributes || GetTupleArity(type) != 0;
            SavesKSerializedFields = SerializedDataField != null || typeof(IKSerializedOwner).IsAssignableFrom(type);
            BuildGroups(Root, null);
        }

        public bool UsesBoiledInspector
        {
            get
            {
                if (usesDeep.HasValue) return usesDeep.Value;

                usesDeep = usesSelf;
                if (usesSelf) return true;

                foreach (var member in Members)
                {
                    if (member.Kind != MemberKind.Field) continue;
                    var valueType = GetElementType(member.ValueType) ?? member.ValueType;
                    if (!IsNestedCandidate(valueType)) continue;
                    if (!Get(valueType).UsesBoiledInspector) continue;
                    usesDeep = true;
                    break;
                }

                return usesDeep.Value;
            }
        }

        public static Attribute[] GetTypeAttributes(Type type)
        {
            if (TypeAttributeCache.TryGetValue(type, out var cached)) return cached;

            var attributes = new List<Attribute>();
            foreach (var attribute in type.GetCustomAttributes(typeof(BoiledInspectorAttribute), true)) attributes.Add((Attribute)attribute);
            var processors = new List<AttributeProcessor>();
            AttributeProcessorRegistry.Collect(type, processors);
            foreach (var processor in processors) processor.ProcessSelfAttributes(type, attributes);

            cached = attributes.ToArray();
            TypeAttributeCache[type] = cached;
            return cached;
        }

        public T GetTypeAttribute<T>() where T : Attribute
        {
            foreach (var attribute in TypeAttributes)
                if (attribute is T match) return match;
            return null;
        }

        public static Type GetElementType(Type type)
        {
            if (type.IsArray) return type.GetArrayRank() == 1 ? type.GetElementType() : null;
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>)) return type.GetGenericArguments()[0];
            return null;
        }

        static string AdviceFor(Type type)
        {
            var name = type.Name;

            if (type.IsValueType)
                return $"{name} is a struct, and BoiledInspector adds no saving code to structs. Hold the value in a [KSerializeField] field instead, " +
                       $"or make {name} a partial class.";

            if (typeof(ISerializationCallbackReceiver).IsAssignableFrom(type))
                return $"{name} receives Unity's serialization callbacks (ISerializationCallbackReceiver), so BoiledInspector adds no code to it. Keep a " +
                       $"[SerializeField] KSerializedData field in {name} and call KSerialization.Save from OnBeforeSerialize and KSerialization.Load " +
                       "from OnAfterDeserialize, or hold the value in a [KSerializeField] field instead.";
            foreach (var taken in GeneratedNames)
            {
                if (type.GetMember(taken, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Length == 0) continue;
                return $"{name} has a member named '{taken}', a name the code BoiledInspector adds uses itself. Rename that member (and declare {name} " +
                       "partial if it is not), or hold the value in a [KSerializeField] field instead.";
            }

            return $"Declare {name} partial (and every class it is nested in) so that BoiledInspector adds the code that saves it, or hold the value in a " +
                   "[KSerializeField] field instead.";
        }

        static readonly string[] GeneratedNames = { "kSerializedData", "OnBeforeKSerialize", "OnAfterKDeserialize" };

        public static bool IsNestedCandidate(Type type)
        {
            if (type.IsPrimitive || type.IsEnum || type == typeof(string) || type.IsPointer) return false;
            if (typeof(UnityEngine.Object).IsAssignableFrom(type)) return false;
            if (type.IsGenericTypeDefinition || type.IsInterface || type.IsAbstract && !type.IsSealed) return false;
            var name = type.Namespace;
            if (name != null && (name == "UnityEngine" || name.StartsWith("UnityEngine.", StringComparison.Ordinal) || name == "System" || name.StartsWith("System.", StringComparison.Ordinal) || name.StartsWith("Unity.", StringComparison.Ordinal))) return false;
            return type.IsDefined(typeof(SerializableAttribute), false);
        }

        static bool IsUnityBase(Type type)
        {

            return type == typeof(MonoBehaviour) || type == typeof(ScriptableObject) || type == typeof(Behaviour) || type == typeof(Component) ||
                   type == typeof(UnityEngine.Object) || type == typeof(object) || type == typeof(ValueType) ||
                   type == typeof(UnityEditor.EditorWindow) || type == typeof(UnityEditor.Editor);
        }

        internal static string DoubleSerializationWarning(FieldInfo field)
        {
            var owner = field.DeclaringType;
            if (!IsSerializedCandidate(field) || !typeof(UnityEngine.Object).IsAssignableFrom(owner) && !owner.IsDefined(typeof(SerializableAttribute), false)) return null;

            return $"BoiledInspector: {owner.Name}.{field.Name} is marked [KSerializeField] but is not [NonSerialized], so Unity may serialize it as well. " +
                   "Add [NonSerialized]. It is saved with the [KSerializeField] data either way, and that data is loaded after any copy Unity keeps, " +
                   "so changes made to Unity's copy outside BoiledInspector (another inspector, a SerializedProperty, a merge) would be overwritten.";
        }

        static bool IsSerializedCandidate(FieldInfo field)
        {
            if (field.IsStatic || field.IsLiteral || field.IsInitOnly || field.IsNotSerialized) return false;
            return field.IsPublic || field.IsDefined(typeof(SerializeField), false) || field.IsDefined(typeof(SerializeReference), false);
        }

        static List<Attribute> CollectAttributes(Type parentType, MemberInfo member, List<AttributeProcessor> processors, out bool hasOwn)
        {
            var attributes = new List<Attribute>();
            foreach (var attribute in member.GetCustomAttributes(true)) attributes.Add((Attribute)attribute);
            foreach (var processor in processors) processor.ProcessChildMemberAttributes(parentType, member, attributes);

            hasOwn = false;
            foreach (var attribute in attributes)
            {

                if (!(attribute is BoiledInspectorAttribute) && !ExtensionRegistry.Handles(attribute.GetType())) continue;
                hasOwn = true;
                break;
            }

            return attributes;
        }

        static void AddImplicitButton(List<Attribute> attributes)
        {
            var grouped = false;
            foreach (var attribute in attributes)
            {

                if (attribute is ButtonAttribute || attribute is OnInspectorGUIAttribute ||
                    attribute is OnInspectorInitAttribute || attribute is OnInspectorDisposeAttribute ||
                    attribute is OnInspectorDisableAttribute || attribute is OnInspectorDestroyAttribute) return;
                if (attribute is ButtonGroupAttribute || attribute is ResponsiveButtonGroupAttribute) grouped = true;
            }

            if (grouped) attributes.Add(new ButtonAttribute());
        }

        static Attribute[] WithTypeAttributes(List<Attribute> attributes, Type valueType)
        {
            if (IsNestedCandidate(valueType)) AddValueAttributes(attributes, valueType);
            return attributes.ToArray();
        }

        public static void AddValueAttributes(List<Attribute> attributes, Type valueType)
        {
            foreach (var attribute in GetTypeAttributes(valueType))
                if (!(attribute is PropertyGroupAttribute)) attributes.Add(attribute);
        }

        static bool Has<T>(List<Attribute> attributes)
        {
            foreach (var attribute in attributes)
                if (attribute is T) return true;
            return false;
        }

        readonly struct GroupEntry
        {
            public readonly PropertyGroupAttribute Attribute;

            public readonly string GroupPath;

            public readonly string Path;

            public readonly bool OnType;

            public GroupEntry(PropertyGroupAttribute attribute, string groupPath, bool onType)
            {
                Attribute = attribute;
                GroupPath = groupPath;

                Path = attribute is TabGroupAttribute tab ? groupPath + "/#" + tab.TabName : groupPath;
                OnType = onType;
            }
        }

        Dictionary<MemberInfo, List<LayoutNode>> toggleLayouts;

        public List<LayoutNode> WithoutSwitch(MemberInfo member)
        {

            toggleLayouts ??= new Dictionary<MemberInfo, List<LayoutNode>>();
            if (toggleLayouts.TryGetValue(member, out var layout)) return layout;
            layout = new List<LayoutNode>();
            BuildGroups(layout, member);
            toggleLayouts.Add(member, layout);
            return layout;
        }

        void BuildGroups(List<LayoutNode> root, MemberInfo excluded)
        {
            var groups = new Dictionary<string, GroupNode>();
            var sequence = 0;
            var entries = new List<GroupEntry>();

            var typeEntries = new List<GroupEntry>();
            string typePath = null;
            foreach (var attribute in TypeAttributes)
            {
                if (!(attribute is PropertyGroupAttribute group)) continue;
                var entry = new GroupEntry(group, group.GroupID, true);
                typeEntries.Add(entry);
                if (typePath == null || entry.Path.Length > typePath.Length) typePath = entry.Path;
            }

            var ordered = new MemberLayout[Members.Length];
            Array.Copy(Members, ordered, Members.Length);
            var declaration = new Dictionary<MemberLayout, int>(Members.Length);
            for (var i = 0; i < Members.Length; i++) declaration[Members[i]] = i;
            Array.Sort(ordered, (a, b) =>
            {
                var byOrder = a.Order.CompareTo(b.Order);
                return byOrder != 0 ? byOrder : declaration[a].CompareTo(declaration[b]);
            });

            foreach (var member in ordered)
            {
                if (member.Member == excluded) continue;
                var memberNode = new MemberNode(member) { Order = member.Order, Sequence = sequence++ };

                entries.Clear();
                entries.AddRange(typeEntries);
                string own = null;
                foreach (var attribute in member.Attributes)
                {
                    if (!(attribute is PropertyGroupAttribute group)) continue;
                    var entry = new GroupEntry(group, PlaceInTypeGroup(group.GroupID, typeEntries, typePath), false);
                    entries.Add(entry);
                    if (own == null || entry.Path.Length > own.Length) own = entry.Path;
                }

                var deepest = own == null || typePath != null && IsSameOrAncestor(own, typePath) ? typePath : own;
                if (deepest == null)
                {
                    root.Add(memberNode);
                    continue;
                }

                foreach (var entry in entries) EnsureGroup(root, groups, entry.Path, entry.Attribute, entry.GroupPath, memberNode);
                groups[deepest].Children.Add(memberNode);

                foreach (var entry in entries)
                {

                    if (entry.OnType || !IsSameOrAncestor(entry.Path, deepest)) continue;
                    var group = groups[entry.GroupPath];
                    var child = ChildOnBranch(groups, group, deepest, memberNode);
                    if (!group.ChildSettings.ContainsKey(child)) group.ChildSettings[child] = entry.Attribute;
                }
            }

            SortChildren(root);
        }

        static string PlaceInTypeGroup(string groupPath, List<GroupEntry> typeEntries, string typePath)
        {
            if (typePath == null) return groupPath;
            foreach (var entry in typeEntries)
                if (IsSameOrAncestor(entry.GroupPath, groupPath)) return groupPath;
            return typePath + "/" + groupPath;
        }

        static bool IsSameOrAncestor(string path, string descendant)
        {
            return descendant == path || descendant.StartsWith(path, StringComparison.Ordinal) && descendant.Length > path.Length && descendant[path.Length] == '/';
        }

        static GroupNode EnsureGroup(List<LayoutNode> root, Dictionary<string, GroupNode> groups, string path, PropertyGroupAttribute attribute, string groupPath, MemberNode firstMember)
        {
            if (groups.TryGetValue(path, out var existing))
            {
                if (attribute != null) Define(existing, attribute, groupPath, path);
                return existing;
            }

            var node = new GroupNode(path) { Order = firstMember.Order, Sequence = firstMember.Sequence };
            groups[path] = node;
            if (attribute != null) Define(node, attribute, groupPath, path);

            var slash = path.LastIndexOf('/');
            if (slash < 0) root.Add(node);
            else
            {

                var parentPath = path.Substring(0, slash);
                var parentAttribute = attribute is TabGroupAttribute && parentPath == groupPath ? attribute : null;
                EnsureGroup(root, groups, parentPath, parentAttribute, groupPath, firstMember).Children.Add(node);
            }

            return node;
        }

        static void Define(GroupNode node, PropertyGroupAttribute attribute, string groupPath, string path)
        {
            if (attribute is TabGroupAttribute tab && path != groupPath)
            {
                node.TabName = tab.TabName;
                node.Definition ??= attribute;
                return;
            }

            if (path != groupPath) return;
            node.Definition ??= attribute;
            if (attribute.HasOrder) node.Order = attribute.Order;
        }

        static LayoutNode ChildOnBranch(Dictionary<string, GroupNode> groups, GroupNode group, string deepest, MemberNode member)
        {
            if (deepest == group.Path) return member;
            var next = deepest.IndexOf('/', group.Path.Length + 1);
            return groups[next < 0 ? deepest : deepest.Substring(0, next)];
        }

        static void SortChildren(List<LayoutNode> nodes)
        {

            for (var i = 1; i < nodes.Count; i++)
            {
                var node = nodes[i];
                var j = i - 1;
                while (j >= 0 && Compare(nodes[j], node) > 0)
                {
                    nodes[j + 1] = nodes[j];
                    j--;
                }

                nodes[j + 1] = node;
            }

            foreach (var node in nodes)
                if (node is GroupNode group) SortChildren(group.Children);
        }

        static int Compare(LayoutNode a, LayoutNode b)
        {
            var byOrder = a.Order.CompareTo(b.Order);
            return byOrder != 0 ? byOrder : a.Sequence.CompareTo(b.Sequence);
        }
    }
}

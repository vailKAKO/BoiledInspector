using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using Microsoft.CodeAnalysis;
using BoiledInspector.SourceGenerator;
using Microsoft.CodeAnalysis.Diagnostics;

namespace BoiledInspector.Analyzers
{

    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class NotSavedInPlaceAnalyzer : DiagnosticAnalyzer
    {

        internal static readonly DiagnosticDescriptor NotSavedInPlace = new DiagnosticDescriptor(
            "KI0005",
            "A field Unity serializes holds a value whose [KSerializeField] fields nothing saves",
            "Unity serializes '{0}' in place, but nothing saves the [KSerializeField] fields of its '{1}': {2}. Or mark '{0}' [KSerializeField, NonSerialized], " +
            "and the object that holds it saves the whole value.",
            "BoiledInspector",
            DiagnosticSeverity.Error,
            true,
            "A [Serializable] class is saved by its own generated code when it is partial, or as part of a [KSerializeField] value that holds it. " +
            "Held directly in a field Unity serializes, it needs the first: without it, edits to those fields are lost.",
            customTags: WellKnownDiagnosticTags.CompilationEnd);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(NotSavedInPlace);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(static start =>
            {
                var known = new KnownTypes(start.Compilation);
                var fields = new FieldTypes(start.Compilation);
                if (!known.Complete || !fields.Complete) return;
                var holders = new HolderMap(known, fields);
                start.RegisterSymbolAction(symbol => holders.Add((INamedTypeSymbol)symbol.Symbol), SymbolKind.NamedType);
                start.RegisterCompilationEndAction(end => holders.Find(end.ReportDiagnostic, end.CancellationToken));
            });
        }
    }

    internal readonly struct FieldTypes
    {
        public readonly INamedTypeSymbol SerializeField;
        public readonly INamedTypeSymbol SerializeReference;
        public readonly INamedTypeSymbol NonSerialized;
        public readonly INamedTypeSymbol List;
        public readonly INamedTypeSymbol Dictionary;
        public readonly INamedTypeSymbol HashSet;

        public FieldTypes(Compilation compilation)
        {
            SerializeField = compilation.GetTypeByMetadataName("UnityEngine.SerializeField");
            SerializeReference = compilation.GetTypeByMetadataName("UnityEngine.SerializeReference");
            NonSerialized = compilation.GetTypeByMetadataName("System.NonSerializedAttribute");
            List = compilation.GetTypeByMetadataName("System.Collections.Generic.List`1");
            Dictionary = compilation.GetTypeByMetadataName("System.Collections.Generic.Dictionary`2");
            HashSet = compilation.GetTypeByMetadataName("System.Collections.Generic.HashSet`1");
        }

        public bool Complete => SerializeField != null && SerializeReference != null && NonSerialized != null && List != null && Dictionary != null && HashSet != null;
    }

    internal sealed class HolderMap
    {
        readonly KnownTypes known;
        readonly FieldTypes fields;
        readonly ConcurrentDictionary<INamedTypeSymbol, Holder[]> byType = new ConcurrentDictionary<INamedTypeSymbol, Holder[]>(SymbolEqualityComparer.Default);
        readonly ConcurrentQueue<INamedTypeSymbol> roots = new ConcurrentQueue<INamedTypeSymbol>();

        public HolderMap(KnownTypes known, FieldTypes fields)
        {
            this.known = known;
            this.fields = fields;
        }

        bool HasSavingCode(INamedTypeSymbol value)
        {
            if (OwnerPlan.Implements(value, known.Owner)) return true;
            for (var current = value; current != null; current = current.BaseType)
                if (OwnerPlan.DeclaresDataField(current, known)) return true;
            return false;
        }

        readonly struct Holder
        {
            public readonly IFieldSymbol Field;
            public readonly INamedTypeSymbol Value;
            public readonly bool IsReference;

            public Holder(IFieldSymbol field, INamedTypeSymbol value, bool isReference)
            {
                Field = field;
                Value = value;
                IsReference = isReference;
            }
        }

        public void Add(INamedTypeSymbol type)
        {
            if (type.TypeKind != TypeKind.Class && type.TypeKind != TypeKind.Struct) return;
            if (type.TypeKind == TypeKind.Class && OwnerPlan.IsUnityObject(type, known)) roots.Enqueue(type);

            List<Holder> holders = null;
            foreach (var member in type.GetMembers())
            {
                if (!(member is IFieldSymbol field) || field.IsStatic || field.IsConst || field.IsReadOnly) continue;

                var value = ValueOf(field.Type);
                if (value == null || !IsSerializedByUnity(field, out var isReference)) continue;
                (holders ??= new List<Holder>()).Add(new Holder(field, value, isReference));
            }

            if (holders != null) byType[type] = holders.ToArray();
        }

        bool IsSerializedByUnity(IFieldSymbol field, out bool isReference)
        {
            isReference = false;
            var serializeField = false;
            foreach (var attribute in field.GetAttributes())
            {
                var attributeClass = attribute.AttributeClass;
                if (SymbolEqualityComparer.Default.Equals(attributeClass, fields.NonSerialized) || SymbolEqualityComparer.Default.Equals(attributeClass, known.FieldAttribute)) return false;
                if (SymbolEqualityComparer.Default.Equals(attributeClass, fields.SerializeField)) serializeField = true;
                else if (SymbolEqualityComparer.Default.Equals(attributeClass, fields.SerializeReference)) isReference = true;
            }

            return isReference || serializeField || field.DeclaredAccessibility == Accessibility.Public;
        }

        INamedTypeSymbol ValueOf(ITypeSymbol type)
        {
            if (type is IArrayTypeSymbol array)
            {
                if (array.Rank != 1) return null;
                type = array.ElementType;
            }
            else if (type is INamedTypeSymbol list && list.IsGenericType && SymbolEqualityComparer.Default.Equals(list.OriginalDefinition, fields.List))
            {
                type = list.TypeArguments[0];
            }

            if (!(type is INamedTypeSymbol value) || value.SpecialType != SpecialType.None || HasTypeParameter(value)) return null;
            if (value.TypeKind != TypeKind.Class && value.TypeKind != TypeKind.Struct) return null;

            if (value.IsGenericType && SymbolEqualityComparer.Default.Equals(value.OriginalDefinition, fields.List)) return null;
            return value;
        }

        static bool HasTypeParameter(INamedTypeSymbol type)
        {
            foreach (var argument in type.TypeArguments)
            {
                if (argument.TypeKind == TypeKind.TypeParameter) return true;
                if (argument is IArrayTypeSymbol array && array.ElementType.TypeKind == TypeKind.TypeParameter) return true;
                if (argument is INamedTypeSymbol named && HasTypeParameter(named)) return true;
            }

            return type.ContainingType != null && HasTypeParameter(type.ContainingType);
        }

        public void Find(Action<Diagnostic> report, CancellationToken token)
        {
            var reached = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
            var walked = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
            var advice = new Dictionary<INamedTypeSymbol, string>(SymbolEqualityComparer.Default);
            var pending = new Stack<INamedTypeSymbol>();
            foreach (var root in roots)
                if (reached.Add(root)) pending.Push(root);

            while (pending.Count > 0)
            {
                token.ThrowIfCancellationRequested();

                for (var current = pending.Pop(); current != null; current = current.BaseType)
                {
                    var definition = current.OriginalDefinition;
                    if (!walked.Add(definition)) break;
                    if (!byType.TryGetValue(definition, out var holders)) continue;
                    foreach (var holder in holders)
                    {
                        var text = AdviceFor(holder, advice, token);
                        if (text != null) report(Diagnostic.Create(NotSavedInPlaceAnalyzer.NotSavedInPlace, LocationOf(holder.Field), NameOf(holder.Field), OwnerPlan.Name(holder.Value), text));
                        if (LeadsInto(holder) && reached.Add(holder.Value.OriginalDefinition)) pending.Push(holder.Value.OriginalDefinition);
                    }
                }
            }
        }

        bool LeadsInto(Holder holder)
        {
            var value = holder.Value;
            if (!value.IsSerializable || OwnerPlan.IsUnityObject(value, known) || value.IsAbstract) return false;
            return !holder.IsReference || value.TypeKind == TypeKind.Class;
        }

        string AdviceFor(Holder holder, Dictionary<INamedTypeSymbol, string> cache, CancellationToken token)
        {
            var value = holder.Value;
            if (!value.IsSerializable || value.IsAbstract || OwnerPlan.IsUnityObject(value, known)) return null;

            if (holder.IsReference && (value.TypeKind != TypeKind.Class || !value.IsSealed)) return null;
            if (!cache.TryGetValue(value, out var text)) cache[value] = text = Advise(value, token);
            return text;
        }

        string Advise(INamedTypeSymbol value, CancellationToken token)
        {
            INamedTypeSymbol declaring = null;
            var lost = false;
            for (var current = value; current != null; current = current.BaseType)
            {
                foreach (var member in current.GetMembers())
                {
                    if (!(member is IFieldSymbol field) || field.IsStatic || field.IsConst || !IsMarked(field)) continue;
                    declaring ??= current;

                    if (!field.IsReadOnly && IsNotSavedByUnity(field)) lost = true;
                }
            }

            if (!lost || HasSavingCode(value)) return null;
            var receiver = OwnerPlan.ReceiverOf(value, known);

            if (receiver != null && !OwnerPlan.IsInSource(receiver)) return null;

            var name = OwnerPlan.Name(value);
            if (value.TypeKind == TypeKind.Struct) return $"'{name}' is a struct, which BoiledInspector cannot add the code that saves them to; make it a partial class";
            if (receiver != null)
            {
                return $"'{OwnerPlan.Name(receiver)}' receives Unity's serialization callbacks itself, so keep a [SerializeField] KSerializedData field in '{name}' " +
                       "and call KSerialization.Save and KSerialization.Load from those callbacks";
            }

            var target = declaring.OriginalDefinition;
            if (!OwnerPlan.IsInSource(target)) return $"declare '{OwnerPlan.Name(target)}' partial in its assembly so that BoiledInspector adds the code that saves them";
            var notPartial = OwnerPlan.WithoutPartial(target, token);
            if (notPartial.Count > 0) return $"declare {OwnerPlan.List(notPartial)} partial so that BoiledInspector adds the code that saves them";
            var collision = OwnerPlan.CollisionOf(target, token);
            if (collision != null) return $"rename the member '{collision.Name}' of '{OwnerPlan.Name(collision.ContainingType)}' so that BoiledInspector can add the code that saves them";
            return $"declare '{OwnerPlan.Name(target)}' partial so that BoiledInspector adds the code that saves them";
        }

        bool IsMarked(IFieldSymbol field)
        {
            foreach (var attribute in field.GetAttributes())
                if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, known.FieldAttribute)) return true;
            return false;
        }

        bool IsNotSavedByUnity(IFieldSymbol field)
        {
            var serializeField = false;
            var serializeReference = false;

            foreach (var attribute in field.GetAttributes())
            {
                var attributeClass = attribute.AttributeClass;
                if (SymbolEqualityComparer.Default.Equals(attributeClass, fields.NonSerialized)) return true;
                if (SymbolEqualityComparer.Default.Equals(attributeClass, fields.SerializeReference)) serializeReference = true;
                if (SymbolEqualityComparer.Default.Equals(attributeClass, fields.SerializeField)) serializeField = true;
            }

            if (serializeReference) return false;
            if (!serializeField && field.DeclaredAccessibility != Accessibility.Public) return true;
            return CannotSerialize(field.Type);
        }

        bool CannotSerialize(ITypeSymbol type)
        {
            ITypeSymbol item = null;
            if (type is IArrayTypeSymbol array)
            {
                if (array.Rank != 1) return true;
                item = array.ElementType;
            }
            else if (IsList(type))
            {
                item = ((INamedTypeSymbol)type).TypeArguments[0];
            }

            if (item == null) return CannotSerializeItem(type);
            return item is IArrayTypeSymbol || IsList(item) || CannotSerializeItem(item);
        }

        bool IsList(ITypeSymbol type) => type is INamedTypeSymbol named && named.IsGenericType && SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, fields.List);

        bool CannotSerializeItem(ITypeSymbol type)
        {
            if (type.TypeKind == TypeKind.TypeParameter) return false;
            if (type.TypeKind == TypeKind.Delegate || type.TypeKind == TypeKind.Interface || type.SpecialType == SpecialType.System_Object || type.IsTupleType) return true;
            if (!(type is INamedTypeSymbol named)) return false;
            var definition = named.OriginalDefinition;
            if (definition.SpecialType == SpecialType.System_Nullable_T) return true;
            if (SymbolEqualityComparer.Default.Equals(definition, fields.Dictionary) || SymbolEqualityComparer.Default.Equals(definition, fields.HashSet)) return true;
            if (definition.Name == "Tuple" && definition.IsGenericType && definition.ContainingNamespace.Name == "System" && definition.ContainingNamespace.ContainingNamespace.IsGlobalNamespace) return true;
            return named.TypeKind == TypeKind.Class && named.IsAbstract && !OwnerPlan.IsUnityObject(named, known);
        }

        static string NameOf(IFieldSymbol field) => field.ContainingType.Name + "." + (field.AssociatedSymbol ?? field).Name;

        static Location LocationOf(IFieldSymbol field)
        {
            foreach (var location in field.Locations)
                if (location.IsInSource) return location;
            if (field.AssociatedSymbol != null)
                foreach (var location in field.AssociatedSymbol.Locations)
                    if (location.IsInSource) return location;
            return Location.None;
        }
    }
}

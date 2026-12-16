using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace BoiledInspector.SourceGenerator
{

    internal sealed class OwnerPlan : IEquatable<OwnerPlan>
    {

        public readonly string Key;

        public readonly string HintName;
        public readonly string Source;
        public readonly DiagnosticDescriptor Descriptor;
        public readonly Location Location;
        public readonly string[] Arguments;

        OwnerPlan(string key, string source, DiagnosticDescriptor descriptor, Location location, string[] arguments)
        {
            Key = key;
            HintName = HintNameOf(key);
            Source = source;
            Descriptor = descriptor;
            Location = location;
            Arguments = arguments;
        }

        public static OwnerPlan For(INamedTypeSymbol type, in KnownTypes known, CancellationToken token)
        {
            if (!known.Complete) return null;
            var finding = Classify(type, known, token);
            if (finding.Outcome == Outcome.Nothing) return null;

            var key = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            var location = type.Locations.Length > 0 ? type.Locations[0] : Location.None;
            switch (finding.Outcome)
            {
                case Outcome.ReceivesCallbacks:
                    var through = SymbolEqualityComparer.Default.Equals(finding.Receiver, type) ? string.Empty : $" through its base class '{Name(finding.Receiver)}'";
                    return new OwnerPlan(key, null, Diagnostics.ReceivesCallbacks, location, new[] { Name(type), through });
                case Outcome.InheritsCallbacks:
                    return new OwnerPlan(key, null, Diagnostics.InheritsCallbacks, location, new[] { Name(type), Name(finding.Receiver) });
                case Outcome.NotPartial:
                    return new OwnerPlan(key, null, Diagnostics.NotPartial, location, new[] { Name(type), List(finding.NotPartial) });
                case Outcome.Collides:
                    var member = finding.Collision;
                    var memberName = SymbolEqualityComparer.Default.Equals(member.ContainingType, type) ? member.Name : Name(member.ContainingType) + "." + member.Name;
                    var hint = member.Name == DataFieldName ? string.Empty : $", or, to run code around saving, write it as 'partial void {member.Name}() {{ ... }}' with no access modifier";
                    var memberLocation = IsInSource(member) ? member.Locations[0] : location;
                    return new OwnerPlan(key, null, Diagnostics.NameTaken, memberLocation, new[] { Name(type), memberName, hint });
                default:
                    return new OwnerPlan(key, CallbackSource.Write(type), null, null, null);
            }
        }

        internal const string DataFieldName = "kSerializedData";

        static readonly string[] HookNames = { "OnBeforeKSerialize", "OnAfterKDeserialize" };

        enum Outcome
        {
            Nothing,
            Generate,
            ReceivesCallbacks,
            InheritsCallbacks,
            NotPartial,
            Collides,
        }

        readonly struct Finding
        {
            public readonly Outcome Outcome;
            public readonly INamedTypeSymbol Receiver;
            public readonly List<INamedTypeSymbol> NotPartial;
            public readonly ISymbol Collision;

            public Finding(Outcome outcome, INamedTypeSymbol receiver = null, List<INamedTypeSymbol> notPartial = null, ISymbol collision = null)
            {
                Outcome = outcome;
                Receiver = receiver;
                NotPartial = notPartial;
                Collision = collision;
            }
        }

        static Finding Classify(INamedTypeSymbol type, in KnownTypes known, CancellationToken token)
        {
            if (type.TypeKind != TypeKind.Class || !DeclaresSavedField(type, known)) return new Finding(Outcome.Nothing);
            var unityObject = IsUnityObject(type, known);
            if (!unityObject && !IsSerializable(type, known) || IsSavedAlready(type, known, token)) return new Finding(Outcome.Nothing);

            var receiver = ReceiverOf(type, known);
            var notPartial = WithoutPartial(type, token);
            var collision = CollisionOf(type, token);
            if (!unityObject) return new Finding(receiver == null && notPartial.Count == 0 && collision == null ? Outcome.Generate : Outcome.Nothing);
            if (receiver != null) return new Finding(IsInSource(receiver) ? Outcome.ReceivesCallbacks : Outcome.InheritsCallbacks, receiver);
            if (notPartial.Count > 0) return new Finding(Outcome.NotPartial, notPartial: notPartial);
            if (collision != null) return new Finding(Outcome.Collides, collision: collision);
            return new Finding(Outcome.Generate);
        }

        internal static bool DeclaresSavedField(INamedTypeSymbol type, in KnownTypes known)
        {
            foreach (var member in type.GetMembers())
            {
                if (!(member is IFieldSymbol field) || field.IsStatic || field.IsConst) continue;
                foreach (var attribute in field.GetAttributes())
                    if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, known.FieldAttribute)) return true;
            }

            return false;
        }

        internal static bool DeclaresDataField(INamedTypeSymbol type, in KnownTypes known)
        {
            foreach (var member in type.GetMembers())
                if (member is IFieldSymbol field && !field.IsStatic && SymbolEqualityComparer.Default.Equals(field.Type, known.Data)) return true;
            return false;
        }

        internal static bool IsUnityObject(INamedTypeSymbol type, in KnownTypes known)
        {
            for (var current = type.BaseType; current != null; current = current.BaseType)
                if (SymbolEqualityComparer.Default.Equals(current, known.UnityObject)) return true;
            return false;
        }

        static bool IsSerializable(INamedTypeSymbol type, in KnownTypes known)
        {
            foreach (var attribute in type.GetAttributes())
                if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, known.Serializable)) return true;
            return false;
        }

        static bool IsSavedAlready(INamedTypeSymbol type, in KnownTypes known, CancellationToken token)
        {
            foreach (var implemented in type.AllInterfaces)
                if (SymbolEqualityComparer.Default.Equals(implemented, known.Owner)) return true;
            if (DeclaresDataField(type, known)) return true;

            for (var current = type.BaseType; current != null; current = current.BaseType)
            {
                if (DeclaresDataField(current, known)) return true;

                if (IsInSource(current) && Classify(current, known, token).Outcome != Outcome.Nothing) return true;
            }

            return false;
        }

        internal static INamedTypeSymbol ReceiverOf(INamedTypeSymbol type, in KnownTypes known)
        {
            if (!Implements(type, known.Receiver)) return null;
            for (var current = type; current != null; current = current.BaseType)
            {
                foreach (var declared in current.Interfaces)
                    if (SymbolEqualityComparer.Default.Equals(declared, known.Receiver) || Implements(declared, known.Receiver)) return current;
            }

            return type;
        }

        internal static bool Implements(INamedTypeSymbol type, INamedTypeSymbol @interface)
        {
            foreach (var implemented in type.AllInterfaces)
                if (SymbolEqualityComparer.Default.Equals(implemented, @interface)) return true;
            return false;
        }

        internal static bool IsInSource(ISymbol symbol)
        {
            foreach (var location in symbol.Locations)
                if (location.IsInSource) return true;
            return false;
        }

        internal static ISymbol CollisionOf(INamedTypeSymbol type, CancellationToken token)
        {
            foreach (var member in type.GetMembers(DataFieldName)) return member;
            foreach (var hook in HookNames)
            {
                foreach (var member in type.GetMembers(hook))
                    if (!IsHookImplementation(member, token)) return member;
            }

            for (var current = type.BaseType; current != null; current = current.BaseType)
            {
                foreach (var member in current.GetMembers(DataFieldName))
                    if (member.DeclaredAccessibility != Accessibility.Private) return member;
                foreach (var hook in HookNames)
                {
                    foreach (var member in current.GetMembers(hook))
                        if (member.DeclaredAccessibility != Accessibility.Private) return member;
                }
            }

            return null;
        }

        static bool IsHookImplementation(ISymbol member, CancellationToken token)
        {
            if (!(member is IMethodSymbol method) || !method.ReturnsVoid || method.Parameters.Length != 0 || method.Arity != 0 || method.IsStatic) return false;
            foreach (var reference in method.DeclaringSyntaxReferences)
            {
                if (!(reference.GetSyntax(token) is MethodDeclarationSyntax declaration)) return false;
                if (declaration.Body == null && declaration.ExpressionBody == null || !declaration.Modifiers.Any(SyntaxKind.PartialKeyword)) return false;
                foreach (var modifier in declaration.Modifiers)
                {
                    if (modifier.IsKind(SyntaxKind.PublicKeyword) || modifier.IsKind(SyntaxKind.PrivateKeyword) || modifier.IsKind(SyntaxKind.ProtectedKeyword) ||
                        modifier.IsKind(SyntaxKind.InternalKeyword)) return false;
                }
            }

            return true;
        }

        internal static List<INamedTypeSymbol> WithoutPartial(INamedTypeSymbol type, CancellationToken token)
        {
            var missing = new List<INamedTypeSymbol>();
            for (var current = type; current != null; current = current.ContainingType)
                if (!IsPartial(current, token)) missing.Insert(0, current);
            return missing;
        }

        static bool IsPartial(INamedTypeSymbol type, CancellationToken token)
        {
            foreach (var reference in type.DeclaringSyntaxReferences)
                if (reference.GetSyntax(token) is TypeDeclarationSyntax declaration && declaration.Modifiers.Any(SyntaxKind.PartialKeyword)) return true;
            return false;
        }

        internal static string Name(INamedTypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);

        internal static string List(List<INamedTypeSymbol> types)
        {
            var builder = new StringBuilder();
            for (var i = 0; i < types.Count; i++)
            {
                if (i > 0) builder.Append(i == types.Count - 1 ? " and " : ", ");
                builder.Append('\'').Append(Name(types[i])).Append('\'');
            }

            return builder.ToString();
        }

        static string HintNameOf(string key)
        {
            var builder = new StringBuilder(key.Length + 20);
            var start = key.StartsWith("global::", StringComparison.Ordinal) ? "global::".Length : 0;
            for (var i = start; i < key.Length; i++)
            {
                var c = key[i];
                builder.Append(c < 128 && (char.IsLetterOrDigit(c) || c == '.' || c == '_') ? c : '_');
            }

            return builder.Append(".KSerialization.g.cs").ToString();
        }

        public bool Equals(OwnerPlan other)
        {
            if (other is null) return false;
            if (ReferenceEquals(this, other)) return true;
            if (Key != other.Key || Source != other.Source || !ReferenceEquals(Descriptor, other.Descriptor) || !Equals(Location, other.Location)) return false;
            if (Arguments == null || other.Arguments == null) return Arguments == other.Arguments;
            if (Arguments.Length != other.Arguments.Length) return false;
            for (var i = 0; i < Arguments.Length; i++)
                if (Arguments[i] != other.Arguments[i]) return false;
            return true;
        }

        public override bool Equals(object obj) => Equals(obj as OwnerPlan);

        public override int GetHashCode() => Key.GetHashCode();
    }
}

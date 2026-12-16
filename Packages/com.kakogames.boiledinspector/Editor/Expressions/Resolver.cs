using System;
using System.Collections.Generic;
using System.Linq.Expressions;

namespace BoiledInspector.Editor.Expressions
{
    internal delegate object ResolverDelegate(object owner, object value, object root, int index);

    internal sealed class Resolver
    {
        static readonly Dictionary<(Type Owner, Type Value, string Source), Resolver> Cache =
            new Dictionary<(Type, Type, string), Resolver>();

        readonly ResolverDelegate invoke;

        public string Source { get; }
        public string Error { get; }
        public Type ResultType { get; }
        public bool IsValid => invoke != null;

        public bool IsContextFree { get; }

        Resolver(string source, ResolverDelegate invoke, Type resultType, bool isContextFree, string error)
        {
            Source = source;
            this.invoke = invoke;
            ResultType = resultType;
            IsContextFree = isContextFree;
            Error = error;
        }

        public static Resolver Get(string source, Type ownerType, Type valueType)
        {
            source ??= string.Empty;
            var key = (ownerType, valueType, source);
            if (Cache.TryGetValue(key, out var cached)) return cached;

            Resolver resolver = TryGetPlainMember(source, ownerType);
            if (resolver != null)
            {
                Cache[key] = resolver;
                return resolver;
            }

            try
            {
                var isExpression = source.Length > 0 && source[0] == '@';
                var body = isExpression || source.Length > 0 && source[0] == '$' ? source.Substring(1) : source;
                var parser = new ExpressionParser(body, ownerType, valueType, !isExpression);
                var parsed = parser.ParseToEnd();
                var boxed = parsed.Type == typeof(void)
                    ? (Expression)Expression.Block(parsed, Expression.Constant(null, typeof(object)))
                    : Expression.Convert(parsed, typeof(object));
                var lambda = Expression.Lambda<ResolverDelegate>(boxed, parser.OwnerParameter, parser.ValueParameter, parser.RootParameter, parser.IndexParameter);
                resolver = new Resolver(source, lambda.Compile(), parsed.Type, !parser.UsesContext, null);
            }
            catch (Exception e) when (e is ExpressionException || e is ArgumentException || e is InvalidOperationException)
            {
                resolver = new Resolver(source, null, null, false, $"'{source}' on {ownerType?.Name ?? "(no owner)"}: {e.Message}");
            }

            Cache[key] = resolver;
            return resolver;
        }

        static Resolver TryGetPlainMember(string source, Type ownerType)
        {
            if (ownerType == null || source.Length == 0 || source[0] == '@') return null;
            var name = source[0] == '$' ? source.Substring(1) : source;
            foreach (var c in name)
                if (!char.IsLetterOrDigit(c) && c != '_') return null;

            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.DeclaredOnly | System.Reflection.BindingFlags.Instance |
                                                         System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            for (var type = ownerType; type != null; type = type.BaseType)
            {
                var field = type.GetField(name, flags);
                if (field != null)
                {
                    if (field.IsLiteral) return null;
                    return new Resolver(source, field.IsStatic ? (ResolverDelegate)((owner, value, root, index) => field.GetValue(null)) : (owner, value, root, index) => field.GetValue(owner),
                        field.FieldType, field.IsStatic, null);
                }

                var property = type.GetProperty(name, flags);
                var getter = property?.GetGetMethod(true);
                if (getter != null && property.GetIndexParameters().Length == 0)
                {
                    return new Resolver(source, getter.IsStatic ? (ResolverDelegate)((owner, value, root, index) => property.GetValue(null)) : (owner, value, root, index) => property.GetValue(owner),
                        property.PropertyType, getter.IsStatic, null);
                }
            }

            return null;
        }

        public object Invoke(object owner, object value, object root, int index) => invoke(owner, value, root, index);

        public static bool IsDynamicText(string text) => !string.IsNullOrEmpty(text) && (text[0] == '@' || text[0] == '$') && text.Length > 1;

        public static bool IsTruthy(object value)
        {
            switch (value)
            {
                case null: return false;
                case bool flag: return flag;
                case string text: return text.Length > 0;
                case UnityEngine.Object unityObject: return unityObject != null;
                default: return true;
            }
        }
    }
}

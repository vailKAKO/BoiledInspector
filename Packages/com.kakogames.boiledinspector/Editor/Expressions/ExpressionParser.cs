using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;

namespace BoiledInspector.Editor.Expressions
{

    internal sealed class ExpressionParser
    {
        const BindingFlags DeclaredAll = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic;

        readonly struct Operand
        {
            public readonly Expression Value;
            public readonly Type TypeReference;
            public readonly Expression MethodTarget;
            public readonly Type MethodOwner;
            public readonly string MethodName;

            public Operand(Expression value)
            {
                Value = value;
                TypeReference = null;
                MethodTarget = null;
                MethodOwner = null;
                MethodName = null;
            }

            public Operand(Type typeReference)
            {
                Value = null;
                TypeReference = typeReference;
                MethodTarget = null;
                MethodOwner = null;
                MethodName = null;
            }

            public Operand(Expression methodTarget, Type methodOwner, string methodName)
            {
                Value = null;
                TypeReference = null;
                MethodTarget = methodTarget;
                MethodOwner = methodOwner;
                MethodName = methodName;
            }

            public bool IsMethodGroup => MethodName != null;
        }

        readonly List<Token> tokens;
        readonly Type ownerType;
        readonly bool invokeBareMethods;
        int position;

        public ParameterExpression OwnerParameter { get; } = Expression.Parameter(typeof(object), "owner");
        public ParameterExpression ValueParameter { get; } = Expression.Parameter(typeof(object), "value");
        public ParameterExpression RootParameter { get; } = Expression.Parameter(typeof(object), "root");
        public ParameterExpression IndexParameter { get; } = Expression.Parameter(typeof(int), "index");

        readonly Type valueType;

        public bool UsesContext { get; private set; }

        public ExpressionParser(string source, Type ownerType, Type valueType, bool invokeBareMethods)
        {
            tokens = ExpressionLexer.Tokenize(source);
            this.ownerType = ownerType;
            this.valueType = valueType ?? typeof(object);
            this.invokeBareMethods = invokeBareMethods;
        }

        Token Current => tokens[position];

        public Expression ParseToEnd()
        {
            var result = ParseAssignment();
            if (Current.Kind != TokenKind.End) throw new ExpressionException($"Unexpected '{Current.Text}' at {Current.Position}");
            return result;
        }

        bool TryConsume(string symbol)
        {
            if (!Current.IsSymbol(symbol)) return false;
            position++;
            return true;
        }

        void Expect(string symbol)
        {
            if (!TryConsume(symbol)) throw new ExpressionException($"Expected '{symbol}' at {Current.Position} but found '{Current.Text}'");
        }

        Expression ParseAssignment()
        {
            var left = ParseTernary();
            if (!TryConsume("=")) return left;

            var right = ParseAssignment();
            if (!(left is MemberExpression) && !(left is IndexExpression)) throw new ExpressionException("The left side of '=' must be a field, property or indexer");
            return Expression.Assign(left, ConvertTo(right, left.Type, "assignment"));
        }

        Expression ParseTernary()
        {
            var condition = ParseCoalesce();
            if (!TryConsume("?")) return condition;

            var whenTrue = ParseAssignment();
            Expect(":");
            var whenFalse = ParseAssignment();
            Unify(ref whenTrue, ref whenFalse);
            return Expression.Condition(ToBool(condition), whenTrue, whenFalse);
        }

        Expression ParseCoalesce()
        {
            var left = ParseBinary(0);
            if (!TryConsume("??")) return left;

            var right = ParseCoalesce();
            if (left.Type.IsValueType && Nullable.GetUnderlyingType(left.Type) == null) return left;
            if (IsNullConstant(right)) right = Expression.Constant(null, left.Type);
            if (!left.Type.IsAssignableFrom(right.Type) && !(Nullable.GetUnderlyingType(left.Type) == right.Type))
            {
                left = Expression.Convert(left, typeof(object));
                right = Expression.Convert(right, typeof(object));
            }

            return Expression.Coalesce(left, right);
        }

        static readonly string[][] BinaryLevels =
        {
            new[] { "||" },
            new[] { "&&" },
            new[] { "|" },
            new[] { "^" },
            new[] { "&" },
            new[] { "==", "!=" },
            new[] { "<", ">", "<=", ">=" },
            new[] { "<<", ">>" },
            new[] { "+", "-" },
            new[] { "*", "/", "%" },
        };

        Expression ParseBinary(int level)
        {
            if (level == BinaryLevels.Length) return ParseUnary();

            var left = ParseBinary(level + 1);
            while (true)
            {

                if (level == 6 && Current.Kind == TokenKind.Identifier && (Current.Text == "is" || Current.Text == "as"))
                {
                    var isOperator = Current.Text == "is";
                    position++;
                    var type = ParseTypeName();
                    left = isOperator ? (Expression)Expression.TypeIs(left, type) : Expression.TypeAs(left, type);
                    continue;
                }

                string matched = null;
                foreach (var symbol in BinaryLevels[level])
                {
                    if (!Current.IsSymbol(symbol)) continue;
                    matched = symbol;
                    break;
                }

                if (matched == null) return left;
                position++;
                var right = ParseBinary(level + 1);
                left = MakeBinary(matched, left, right);
            }
        }

        Expression ParseUnary()
        {
            if (TryConsume("!")) return Expression.Not(ToBool(ParseUnary()));
            if (TryConsume("-"))
            {
                var operand = ParseUnary();
                if (!IsNumeric(operand.Type)) throw new ExpressionException($"Cannot negate a value of type {operand.Type.Name}");
                return Expression.Negate(PromoteSmallInteger(operand));
            }

            if (TryConsume("+")) return ParseUnary();
            if (TryConsume("~")) return Expression.OnesComplement(PromoteSmallInteger(ParseUnary()));

            if (Current.IsSymbol("(") && TryParseCast(out var cast)) return cast;

            return ParsePostfix();
        }

        bool TryParseCast(out Expression cast)
        {
            cast = null;
            var start = position;
            position++;
            Type type;
            try
            {
                type = TryParseTypeName();
            }
            catch (ExpressionException)
            {
                type = null;
            }

            if (type == null || !Current.IsSymbol(")"))
            {
                position = start;
                return false;
            }

            position++;

            var next = Current;
            var startsValue = next.Kind == TokenKind.Identifier || next.Kind == TokenKind.Variable || next.Kind == TokenKind.Number ||
                              next.Kind == TokenKind.String || next.Kind == TokenKind.Char || next.IsSymbol("(") || next.IsSymbol("!") || next.IsSymbol("~");
            if (!startsValue || next.IsIdentifier("is") || next.IsIdentifier("as"))
            {
                position = start;
                return false;
            }

            var operand = ParseUnary();
            cast = Expression.Convert(operand, type);
            return true;
        }

        Expression ParsePostfix()
        {
            var operand = ParsePrimary();
            while (true)
            {
                if (TryConsume("."))
                {
                    operand = AccessMember(operand, ReadIdentifier(), false);
                    continue;
                }

                if (TryConsume("?."))
                {
                    operand = AccessMember(operand, ReadIdentifier(), true);
                    continue;
                }

                if (Current.IsSymbol("("))
                {
                    if (!operand.IsMethodGroup) throw new ExpressionException($"Only methods can be called (at {Current.Position})");
                    position++;
                    var arguments = ParseArguments(")");
                    operand = new Operand(Call(operand, arguments));
                    continue;
                }

                if (Current.IsSymbol("["))
                {
                    position++;
                    var arguments = ParseArguments("]");
                    operand = new Operand(Index(RequireValue(operand), arguments));
                    continue;
                }

                return RequireValue(operand);
            }
        }

        string ReadIdentifier()
        {
            if (Current.Kind != TokenKind.Identifier) throw new ExpressionException($"Expected a name at {Current.Position}");
            return tokens[position++].Text;
        }

        Expression RequireValue(Operand operand)
        {
            if (operand.Value != null) return operand.Value;
            if (operand.TypeReference != null) throw new ExpressionException($"'{operand.TypeReference.Name}' is a type, not a value");
            if (!invokeBareMethods) throw new ExpressionException($"Method '{operand.MethodName}' needs parentheses to be called");
            return CallWithImplicitArguments(operand);
        }

        Operand ParsePrimary()
        {
            var token = Current;
            switch (token.Kind)
            {
                case TokenKind.Number:
                case TokenKind.String:
                case TokenKind.Char:
                    position++;
                    return new Operand(Expression.Constant(token.Value));

                case TokenKind.Variable:
                    position++;
                    switch (token.Text)
                    {
                        case "value":
                            UsesContext = true;
                            return new Operand(Expression.Convert(ValueParameter, valueType));
                        case "root":
                            UsesContext = true;
                            return new Operand(RootParameter);
                        case "index":
                            UsesContext = true;
                            return new Operand(IndexParameter);
                        default: throw new ExpressionException($"Unknown variable '${token.Text}'. Use $value, $root or $index");
                    }

                case TokenKind.Symbol when token.Text == "(":
                    position++;
                    var inner = ParseAssignment();
                    Expect(")");
                    return new Operand(inner);

                case TokenKind.Identifier:
                    position++;
                    switch (token.Text)
                    {
                        case "true": return new Operand(Expression.Constant(true));
                        case "false": return new Operand(Expression.Constant(false));
                        case "null": return new Operand(Expression.Constant(null));
                        case "this": return new Operand(OwnerInstance());
                        case "typeof":
                            Expect("(");
                            var type = ParseTypeName();
                            Expect(")");
                            return new Operand(Expression.Constant(type, typeof(Type)));
                        case "new": return new Operand(ParseNew());
                        default: return ResolveName(token.Text);
                    }

                default:
                    throw new ExpressionException($"Unexpected '{token.Text}' at {token.Position}");
            }
        }

        Expression OwnerInstance()
        {
            if (ownerType == null) throw new ExpressionException("There is no owner object in this context");
            UsesContext = true;
            return Expression.Convert(OwnerParameter, ownerType);
        }

        Operand ResolveName(string name)
        {
            if (ownerType != null && TryAccessMember(ownerType, name, null, out var member)) return member;

            if (TypeResolver.TryGetAlias(name, out var alias)) return new Operand(alias);

            var type = TypeResolver.FindSimple(name, ownerType);
            if (type != null) return new Operand(type);

            var start = position;
            var path = name;
            while (Current.IsSymbol(".") && tokens[position + 1].Kind == TokenKind.Identifier)
            {
                path += "." + tokens[position + 1].Text;
                position += 2;
                var qualified = TypeResolver.FindFullName(path);
                if (qualified != null) return new Operand(qualified);
            }

            position = start;
            type = TypeResolver.FindAnywhere(name);
            if (type != null) return new Operand(type);

            throw new ExpressionException(ownerType != null
                ? $"'{name}' is not a member of {ownerType.Name} and not a known type"
                : $"'{name}' is not a known type");
        }

        Type ParseTypeName()
        {
            var type = TryParseTypeName();
            if (type == null) throw new ExpressionException($"Expected a type name at {Current.Position}");
            return type;
        }

        Type TryParseTypeName()
        {
            if (Current.Kind != TokenKind.Identifier) return null;
            var start = position;
            var name = tokens[position++].Text;

            Type type = null;
            var arity = PeekGenericArity();
            var lookupName = arity > 0 ? name + "`" + arity : name;
            if (arity == 0 && TypeResolver.TryGetAlias(name, out var alias)) type = alias;
            type ??= TypeResolver.FindSimple(lookupName, ownerType);
            if (type == null)
            {
                var path = name;
                while (type == null && Current.IsSymbol(".") && tokens[position + 1].Kind == TokenKind.Identifier)
                {
                    path += "." + tokens[position + 1].Text;
                    position += 2;
                    arity = PeekGenericArity();
                    type = TypeResolver.FindFullName(arity > 0 ? path + "`" + arity : path);
                }
            }

            type ??= arity == 0 ? TypeResolver.FindAnywhere(name) : null;
            if (type == null)
            {
                position = start;
                return null;
            }

            if (type.IsGenericTypeDefinition)
            {
                Expect("<");
                var arguments = new List<Type>();
                do
                {
                    arguments.Add(ParseTypeName());
                } while (TryConsume(","));

                Expect(">");
                type = type.MakeGenericType(arguments.ToArray());
            }

            while (Current.IsSymbol(".") && tokens[position + 1].Kind == TokenKind.Identifier)
            {
                var nested = type.GetNestedType(tokens[position + 1].Text, BindingFlags.Public | BindingFlags.NonPublic);
                if (nested == null) break;
                type = nested;
                position += 2;
            }

            while (Current.IsSymbol("[") && tokens[position + 1].IsSymbol("]"))
            {
                position += 2;
                type = type.MakeArrayType();
            }

            if (Current.IsSymbol("?") && type.IsValueType && tokens[position + 1].IsSymbol(")"))
            {
                position++;
                type = typeof(Nullable<>).MakeGenericType(type);
            }

            return type;
        }

        int PeekGenericArity()
        {
            if (!Current.IsSymbol("<")) return 0;
            var depth = 0;
            var arity = 1;
            for (var i = position; i < tokens.Count; i++)
            {
                var token = tokens[i];
                if (token.IsSymbol("<")) depth++;
                else if (token.IsSymbol(">"))
                {
                    if (--depth == 0) return arity;
                }
                else if (token.IsSymbol(">>"))
                {
                    depth -= 2;
                    if (depth <= 0) return arity;
                }
                else if (token.IsSymbol(",") && depth == 1) arity++;
                else if (token.Kind != TokenKind.Identifier && !token.IsSymbol(".") && !token.IsSymbol("[") && !token.IsSymbol("]")) return 0;
            }

            return 0;
        }

        Expression ParseNew()
        {
            Type elementType = null;
            if (!Current.IsSymbol("["))
            {
                var type = ParseTypeName();
                if (Current.IsSymbol("("))
                {
                    position++;
                    var arguments = ParseArguments(")");
                    if (arguments.Count == 0 && type.IsValueType) return Expression.New(type);
                    var constructor = SelectMethod(type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic), arguments, "constructor of " + type.Name);
                    return Expression.New((ConstructorInfo)constructor, ConvertArguments(constructor, arguments));
                }

                if (!type.IsArray) throw new ExpressionException($"Expected '(' after 'new {type.Name}'");
                elementType = type.GetElementType();
            }
            else
            {
                position++;
                Expect("]");
            }

            Expect("{");
            var items = new List<Expression>();
            if (!Current.IsSymbol("}"))
            {
                do
                {
                    items.Add(ParseAssignment());
                } while (TryConsume(",") && !Current.IsSymbol("}"));
            }

            Expect("}");
            if (elementType == null)
            {
                if (items.Count == 0) throw new ExpressionException("An empty array needs its element type: new T[] { }");
                elementType = items[0].Type;
                for (var i = 1; i < items.Count; i++)
                {
                    if (items[i].Type != elementType && !elementType.IsAssignableFrom(items[i].Type)) elementType = typeof(object);
                }
            }

            for (var i = 0; i < items.Count; i++) items[i] = ConvertTo(items[i], elementType, "array element");
            return Expression.NewArrayInit(elementType, items);
        }

        List<Expression> ParseArguments(string closing)
        {
            var arguments = new List<Expression>();
            if (TryConsume(closing)) return arguments;
            do
            {
                arguments.Add(ParseAssignment());
            } while (TryConsume(","));

            Expect(closing);
            return arguments;
        }

        Operand AccessMember(Operand target, string name, bool nullConditional)
        {
            if (target.IsMethodGroup) target = new Operand(RequireValue(target));

            if (target.TypeReference != null)
            {
                var type = target.TypeReference;
                if (type.IsEnum && Enum.IsDefined(type, name)) return new Operand(Expression.Constant(Enum.Parse(type, name), type));
                if (TryAccessMember(type, name, null, out var staticMember, true)) return staticMember;
                var nested = type.GetNestedType(name, BindingFlags.Public | BindingFlags.NonPublic);
                if (nested != null) return new Operand(nested);
                throw new ExpressionException($"'{name}' is not a static member of {type.Name}");
            }

            var instance = target.Value;
            if (IsNullConstant(instance)) throw new ExpressionException($"Cannot read '{name}' of null");

            if (!nullConditional)
            {
                if (TryAccessMember(instance.Type, name, instance, out var member)) return member;
                throw new ExpressionException($"'{name}' is not a member of {instance.Type.Name}");
            }

            if (instance.Type.IsValueType && Nullable.GetUnderlyingType(instance.Type) == null) return AccessMember(target, name, false);

            var temp = Expression.Variable(instance.Type, "target");
            if (!TryAccessMember(instance.Type, name, temp, out var conditional)) throw new ExpressionException($"'{name}' is not a member of {instance.Type.Name}");
            Expression access;
            if (conditional.IsMethodGroup)
            {
                Expect("(");
                access = Call(conditional, ParseArguments(")"));
            }
            else access = conditional.Value;

            var resultType = access.Type == typeof(void) ? typeof(object) : access.Type;
            if (resultType.IsValueType && Nullable.GetUnderlyingType(resultType) == null) resultType = typeof(Nullable<>).MakeGenericType(resultType);
            var whenNotNull = access.Type == typeof(void)
                ? (Expression)Expression.Block(access, Expression.Constant(null, resultType))
                : Expression.Convert(access, resultType);
            return new Operand(Expression.Block(resultType, new[] { temp },
                Expression.Assign(temp, instance),
                Expression.Condition(NullCheck(temp), Expression.Default(resultType), whenNotNull)));
        }

        static Expression NullCheck(Expression value)
        {

            if (typeof(UnityEngine.Object).IsAssignableFrom(value.Type))
            {
                return Expression.Equal(Expression.Convert(value, typeof(UnityEngine.Object)),
                    Expression.Constant(null, typeof(UnityEngine.Object)), false, UnityObjectEquality);
            }

            return Expression.Equal(Expression.Convert(value, typeof(object)), Expression.Constant(null));
        }

        static readonly MethodInfo UnityObjectEquality = typeof(UnityEngine.Object).GetMethod("op_Equality", BindingFlags.Static | BindingFlags.Public);
        static readonly MethodInfo UnityObjectInequality = typeof(UnityEngine.Object).GetMethod("op_Inequality", BindingFlags.Static | BindingFlags.Public);

        bool TryAccessMember(Type type, string name, Expression instance, out Operand result, bool staticOnly = false)
        {
            var isOwnerLookup = instance == null && !staticOnly;
            var hasMethod = false;

            for (var current = type; current != null; current = current.BaseType)
            {
                foreach (var member in current.GetMember(name, MemberTypes.Field | MemberTypes.Property | MemberTypes.Method, DeclaredAll | BindingFlags.Static | BindingFlags.Instance))
                {
                    switch (member)
                    {
                        case FieldInfo field:
                            if (!Usable(field.IsStatic)) break;
                            result = new Operand(field.IsLiteral
                                ? (Expression)Expression.Constant(field.GetRawConstantValue(), field.FieldType)
                                : Expression.Field(field.IsStatic ? null : instance ?? OwnerInstance(), field));
                            return true;

                        case PropertyInfo property:
                            var getter = property.GetGetMethod(true);
                            if (getter == null || property.GetIndexParameters().Length > 0 || !Usable(getter.IsStatic)) break;
                            result = new Operand(Expression.Property(getter.IsStatic ? null : instance ?? OwnerInstance(), property));
                            return true;

                        case MethodInfo method:
                            if (Usable(method.IsStatic)) hasMethod = true;
                            break;
                    }
                }
            }

            if (type.IsInterface)
            {
                foreach (var parent in type.GetInterfaces())
                {
                    if (TryAccessMember(parent, name, instance, out result, staticOnly)) return true;
                }
            }

            if (hasMethod)
            {
                result = new Operand(instance, type, name);
                return true;
            }

            result = default;
            return false;

            bool Usable(bool isStatic) => isOwnerLookup || (isStatic ? instance == null : instance != null);
        }

        Expression Call(Operand group, List<Expression> arguments)
        {
            var candidates = CollectMethods(group);
            var method = (MethodInfo)SelectMethod(candidates, arguments, "method " + group.MethodName);
            return Expression.Call(method.IsStatic ? null : group.MethodTarget ?? OwnerInstance(), method, ConvertArguments(method, arguments));
        }

        Expression CallWithImplicitArguments(Operand group)
        {
            var candidates = CollectMethods(group);
            MethodInfo best = null;
            Expression[] bestArguments = null;
            foreach (MethodInfo method in candidates)
            {
                var parameters = method.GetParameters();
                if (best != null && parameters.Length <= best.GetParameters().Length) continue;

                var arguments = new Expression[parameters.Length];
                var usable = true;
                if (parameters.Length > 0) UsesContext = true;
                for (var i = 0; i < parameters.Length && usable; i++)
                {
                    var parameterType = parameters[i].ParameterType;
                    if (parameterType == typeof(int) && (parameters[i].Name == "index" || valueType != typeof(int) && i > 0)) arguments[i] = IndexParameter;
                    else if (parameterType.IsAssignableFrom(valueType)) arguments[i] = Expression.Convert(Expression.Convert(ValueParameter, valueType), parameterType);
                    else if (valueType == typeof(object)) arguments[i] = Expression.Convert(ValueParameter, parameterType);
                    else if (parameterType == typeof(int)) arguments[i] = IndexParameter;
                    else usable = false;
                }

                if (!usable) continue;
                best = method;
                bestArguments = arguments;
            }

            if (best == null) throw new ExpressionException($"No overload of '{group.MethodName}' can be called without arguments, with the value, or with the index");
            return Expression.Call(best.IsStatic ? null : group.MethodTarget ?? OwnerInstance(), best, bestArguments);
        }

        List<MethodBase> CollectMethods(Operand group)
        {
            var result = new List<MethodBase>();
            var wantInstance = group.MethodTarget != null;
            var ownerLookup = group.MethodTarget == null && group.MethodOwner == ownerType;
            for (var current = group.MethodOwner; current != null; current = current.BaseType)
            {
                foreach (var method in current.GetMethods(DeclaredAll | BindingFlags.Static | BindingFlags.Instance))
                {
                    if (method.Name != group.MethodName || method.IsGenericMethodDefinition) continue;
                    if (!ownerLookup && method.IsStatic == wantInstance) continue;
                    result.Add(method);
                }
            }

            if (group.MethodOwner.IsInterface)
            {
                foreach (var parent in group.MethodOwner.GetInterfaces())
                {
                    foreach (var method in parent.GetMethods())
                        if (method.Name == group.MethodName) result.Add(method);
                }
            }

            return result;
        }

        static MethodBase SelectMethod(IReadOnlyList<MethodBase> candidates, List<Expression> arguments, string description)
        {
            MethodBase best = null;
            var bestScore = -1;
            foreach (var candidate in candidates)
            {
                var parameters = candidate.GetParameters();
                if (parameters.Length < arguments.Count) continue;

                var score = 0;
                var usable = true;
                for (var i = 0; i < parameters.Length && usable; i++)
                {
                    if (i >= arguments.Count)
                    {
                        usable = parameters[i].HasDefaultValue;
                        continue;
                    }

                    var parameterType = parameters[i].ParameterType;
                    var argument = arguments[i];
                    if (argument.Type == parameterType) score += 3;
                    else if (IsNullConstant(argument)) usable = !parameterType.IsValueType || Nullable.GetUnderlyingType(parameterType) != null;
                    else if (parameterType.IsAssignableFrom(argument.Type)) score += 2;
                    else if (IsImplicitNumeric(argument.Type, parameterType)) score += 1;
                    else usable = false;
                }

                if (!usable || score <= bestScore) continue;
                best = candidate;
                bestScore = score;
            }

            if (best == null) throw new ExpressionException($"No matching overload for {description} with {arguments.Count} argument(s)");
            return best;
        }

        static Expression[] ConvertArguments(MethodBase method, List<Expression> arguments)
        {
            var parameters = method.GetParameters();
            var result = new Expression[parameters.Length];
            for (var i = 0; i < parameters.Length; i++)
            {
                result[i] = i < arguments.Count
                    ? ConvertTo(arguments[i], parameters[i].ParameterType, "argument")
                    : Expression.Constant(parameters[i].DefaultValue, parameters[i].ParameterType);
            }

            return result;
        }

        static Expression Index(Expression target, List<Expression> arguments)
        {
            if (target.Type.IsArray)
            {
                if (arguments.Count != 1) throw new ExpressionException("Only one-dimensional arrays can be indexed");
                return Expression.ArrayAccess(target, ConvertTo(arguments[0], typeof(int), "index"));
            }

            for (var type = target.Type; type != null; type = type.BaseType)
            {
                foreach (var property in type.GetProperties(DeclaredAll | BindingFlags.Instance))
                {
                    var parameters = property.GetIndexParameters();
                    if (parameters.Length != arguments.Count || parameters.Length == 0) continue;
                    var converted = new Expression[parameters.Length];
                    var usable = true;
                    for (var i = 0; i < parameters.Length && usable; i++)
                    {
                        usable = CanConvert(arguments[i], parameters[i].ParameterType);
                        if (usable) converted[i] = ConvertTo(arguments[i], parameters[i].ParameterType, "index");
                    }

                    if (usable) return Expression.Property(target, property, converted);
                }
            }

            throw new ExpressionException($"{target.Type.Name} cannot be indexed");
        }

        static bool IsNullConstant(Expression expression) => expression is ConstantExpression { Value: null } constant && constant.Type == typeof(object);

        static bool IsNumeric(Type type) => NumericRank(type) > 0;

        static int NumericRank(Type type)
        {
            if (type.IsEnum) return 0;
            switch (Type.GetTypeCode(type))
            {
                case TypeCode.SByte:
                case TypeCode.Byte:
                case TypeCode.Int16:
                case TypeCode.UInt16:
                case TypeCode.Char:
                    return 1;
                case TypeCode.Int32: return 2;
                case TypeCode.UInt32: return 3;
                case TypeCode.Int64: return 4;
                case TypeCode.UInt64: return 5;
                case TypeCode.Single: return 6;
                case TypeCode.Double: return 7;
                case TypeCode.Decimal: return 8;
                default: return 0;
            }
        }

        static Type TypeOfRank(int rank)
        {
            switch (rank)
            {
                case 3: return typeof(uint);
                case 4: return typeof(long);
                case 5: return typeof(ulong);
                case 6: return typeof(float);
                case 7: return typeof(double);
                case 8: return typeof(decimal);
                default: return typeof(int);
            }
        }

        static bool IsImplicitNumeric(Type from, Type to)
        {
            var fromRank = NumericRank(from);
            var toRank = NumericRank(to);
            return fromRank > 0 && toRank > 1 && fromRank <= toRank;
        }

        static Expression PromoteSmallInteger(Expression expression)
        {
            return NumericRank(expression.Type) == 1 ? Expression.Convert(expression, typeof(int)) : expression;
        }

        static bool CanConvert(Expression expression, Type type)
        {
            if (expression.Type == type) return true;
            if (IsNullConstant(expression)) return !type.IsValueType || Nullable.GetUnderlyingType(type) != null;
            return type.IsAssignableFrom(expression.Type) || IsImplicitNumeric(expression.Type, type);
        }

        static Expression ConvertTo(Expression expression, Type type, string what)
        {
            if (expression.Type == type) return expression;
            if (IsNullConstant(expression))
            {
                if (type.IsValueType && Nullable.GetUnderlyingType(type) == null) throw new ExpressionException($"null cannot be used as {type.Name} ({what})");
                return Expression.Constant(null, type);
            }

            if (type.IsAssignableFrom(expression.Type) || IsImplicitNumeric(expression.Type, type)) return Expression.Convert(expression, type);

            if (expression is ConstantExpression && IsNumeric(expression.Type) && IsNumeric(type)) return Expression.Convert(expression, type);
            throw new ExpressionException($"Cannot convert {expression.Type.Name} to {type.Name} ({what})");
        }

        static void Unify(ref Expression left, ref Expression right)
        {
            if (left.Type == right.Type) return;
            if (IsNullConstant(left) && CanConvert(left, right.Type)) left = Expression.Constant(null, right.Type);
            else if (IsNullConstant(right) && CanConvert(right, left.Type)) right = Expression.Constant(null, left.Type);
            else if (IsNumeric(left.Type) && IsNumeric(right.Type)) PromoteNumeric(ref left, ref right);
            else if (left.Type.IsAssignableFrom(right.Type)) right = Expression.Convert(right, left.Type);
            else if (right.Type.IsAssignableFrom(left.Type)) left = Expression.Convert(left, right.Type);
            else
            {
                left = Expression.Convert(left, typeof(object));
                right = Expression.Convert(right, typeof(object));
            }
        }

        static void PromoteNumeric(ref Expression left, ref Expression right)
        {
            var rank = Math.Max(2, Math.Max(NumericRank(left.Type), NumericRank(right.Type)));
            var type = TypeOfRank(rank);
            if (left.Type != type) left = Expression.Convert(left, type);
            if (right.Type != type) right = Expression.Convert(right, type);
        }

        static Expression ToBool(Expression expression)
        {
            if (expression.Type == typeof(bool)) return expression;
            if (typeof(UnityEngine.Object).IsAssignableFrom(expression.Type))
            {
                return Expression.NotEqual(Expression.Convert(expression, typeof(UnityEngine.Object)),
                    Expression.Constant(null, typeof(UnityEngine.Object)), false, UnityObjectInequality);
            }

            if (!expression.Type.IsValueType) return Expression.NotEqual(expression, Expression.Constant(null, expression.Type));
            if (Nullable.GetUnderlyingType(expression.Type) == typeof(bool)) return Expression.Coalesce(expression, Expression.Constant(false));
            throw new ExpressionException($"A value of type {expression.Type.Name} cannot be used as a condition");
        }

        static readonly MethodInfo StringConcat = typeof(string).GetMethod(nameof(string.Concat), new[] { typeof(object), typeof(object) });
        static readonly MethodInfo ObjectEquals = typeof(object).GetMethod(nameof(Equals), BindingFlags.Static | BindingFlags.Public);

        static Expression MakeBinary(string symbol, Expression left, Expression right)
        {
            switch (symbol)
            {
                case "&&": return Expression.AndAlso(ToBool(left), ToBool(right));
                case "||": return Expression.OrElse(ToBool(left), ToBool(right));
                case "==": return MakeEquality(left, right, false);
                case "!=": return MakeEquality(left, right, true);
            }

            if (symbol == "+" && (left.Type == typeof(string) || right.Type == typeof(string)))
            {
                return Expression.Call(StringConcat, Expression.Convert(left, typeof(object)), Expression.Convert(right, typeof(object)));
            }

            Type enumType = null;
            if (left.Type.IsEnum || right.Type.IsEnum)
            {
                enumType = left.Type.IsEnum ? left.Type : right.Type;
                left = EnumToUnderlying(left);
                right = EnumToUnderlying(right);
            }

            if (symbol == "<<" || symbol == ">>")
            {
                left = PromoteSmallInteger(left);
                right = ConvertTo(right, typeof(int), "shift count");
                return symbol == "<<" ? Expression.LeftShift(left, right) : Expression.RightShift(left, right);
            }

            if (left.Type == typeof(bool) && right.Type == typeof(bool))
            {
                switch (symbol)
                {
                    case "&": return Expression.And(left, right);
                    case "|": return Expression.Or(left, right);
                    case "^": return Expression.ExclusiveOr(left, right);
                }
            }

            if (!IsNumeric(left.Type) || !IsNumeric(right.Type))
            {
                var method = FindOperator(symbol, left.Type, right.Type);
                if (method == null) throw new ExpressionException($"Operator '{symbol}' cannot be applied to {left.Type.Name} and {right.Type.Name}");
                var parameters = method.GetParameters();
                return Expression.Call(method, ConvertTo(left, parameters[0].ParameterType, "operand"), ConvertTo(right, parameters[1].ParameterType, "operand"));
            }

            PromoteNumeric(ref left, ref right);
            Expression result;
            switch (symbol)
            {
                case "+": result = Expression.Add(left, right); break;
                case "-": result = Expression.Subtract(left, right); break;
                case "*": result = Expression.Multiply(left, right); break;
                case "/": result = Expression.Divide(left, right); break;
                case "%": result = Expression.Modulo(left, right); break;
                case "<": return Expression.LessThan(left, right);
                case ">": return Expression.GreaterThan(left, right);
                case "<=": return Expression.LessThanOrEqual(left, right);
                case ">=": return Expression.GreaterThanOrEqual(left, right);
                case "&": result = Expression.And(left, right); break;
                case "|": result = Expression.Or(left, right); break;
                case "^": result = Expression.ExclusiveOr(left, right); break;
                default: throw new ExpressionException($"Unknown operator '{symbol}'");
            }

            var isBitwise = symbol == "&" || symbol == "|" || symbol == "^";
            return enumType != null && isBitwise ? Expression.Convert(result, enumType) : result;
        }

        static Expression EnumToUnderlying(Expression expression)
        {
            return expression.Type.IsEnum ? Expression.Convert(expression, Enum.GetUnderlyingType(expression.Type)) : expression;
        }

        static MethodInfo FindOperator(string symbol, Type left, Type right)
        {
            string name;
            switch (symbol)
            {
                case "+": name = "op_Addition"; break;
                case "-": name = "op_Subtraction"; break;
                case "*": name = "op_Multiply"; break;
                case "/": name = "op_Division"; break;
                case "%": name = "op_Modulus"; break;
                case "<": name = "op_LessThan"; break;
                case ">": name = "op_GreaterThan"; break;
                case "<=": name = "op_LessThanOrEqual"; break;
                case ">=": name = "op_GreaterThanOrEqual"; break;
                case "&": name = "op_BitwiseAnd"; break;
                case "|": name = "op_BitwiseOr"; break;
                case "^": name = "op_ExclusiveOr"; break;
                default: return null;
            }

            return FindOperatorOn(left, name, left, right) ?? FindOperatorOn(right, name, left, right);
        }

        static MethodInfo FindOperatorOn(Type declaring, string name, Type left, Type right)
        {
            for (var type = declaring; type != null; type = type.BaseType)
            {
                foreach (var method in type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly))
                {
                    if (method.Name != name) continue;
                    var parameters = method.GetParameters();
                    if (parameters.Length != 2) continue;
                    if (Accepts(parameters[0].ParameterType, left) && Accepts(parameters[1].ParameterType, right)) return method;
                }
            }

            return null;

            static bool Accepts(Type parameter, Type argument) => parameter.IsAssignableFrom(argument) || IsImplicitNumeric(argument, parameter);
        }

        static Expression MakeEquality(Expression left, Expression right, bool negate)
        {
            Expression result;
            var unityObject = typeof(UnityEngine.Object);
            if (unityObject.IsAssignableFrom(left.Type) || unityObject.IsAssignableFrom(right.Type))
            {
                left = IsNullConstant(left) ? Expression.Constant(null, unityObject) : Expression.Convert(left, unityObject);
                right = IsNullConstant(right) ? Expression.Constant(null, unityObject) : Expression.Convert(right, unityObject);
                return negate
                    ? Expression.NotEqual(left, right, false, UnityObjectInequality)
                    : Expression.Equal(left, right, false, UnityObjectEquality);
            }

            if (IsNullConstant(left) || IsNullConstant(right))
            {
                var other = IsNullConstant(left) ? right : left;
                if (other.Type.IsValueType && Nullable.GetUnderlyingType(other.Type) == null) return Expression.Constant(negate);
                result = Expression.Equal(other, Expression.Constant(null, other.Type));
                return negate ? Expression.Not(result) : result;
            }

            if (left.Type.IsEnum || right.Type.IsEnum)
            {
                left = EnumToUnderlying(left);
                right = EnumToUnderlying(right);
            }

            if (IsNumeric(left.Type) && IsNumeric(right.Type))
            {
                PromoteNumeric(ref left, ref right);
                return negate ? Expression.NotEqual(left, right) : Expression.Equal(left, right);
            }

            if (left.Type == right.Type)
            {
                try
                {
                    return negate ? Expression.NotEqual(left, right) : Expression.Equal(left, right);
                }
                catch (InvalidOperationException)
                {

                }
            }

            result = Expression.Call(ObjectEquals, Expression.Convert(left, typeof(object)), Expression.Convert(right, typeof(object)));
            return negate ? Expression.Not(result) : result;
        }
    }
}

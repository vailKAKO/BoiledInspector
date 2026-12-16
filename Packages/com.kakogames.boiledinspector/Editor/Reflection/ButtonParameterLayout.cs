using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace BoiledInspector.Editor
{

    internal sealed class ButtonParameterLayout
    {
        public readonly ArgumentValueType ValueType;
        public readonly string Label;
        readonly bool hasDefault;
        readonly object defaultValue;

        public ButtonParameterLayout(ParameterInfo parameter)
        {
            ValueType = TypeLayout.GetArgumentType(parameter.ParameterType);
            Label = ObjectNames.NicifyVariableName(parameter.Name);
            hasDefault = parameter.HasDefaultValue;
            defaultValue = hasDefault ? parameter.DefaultValue : null;
        }

        public object CreateValue(out string error)
        {
            error = ValueType.UnsupportedReason;
            return hasDefault ? defaultValue : ValueType.CreateValue(out error);
        }
    }

    internal sealed class ArgumentValueType
    {
        public readonly Type Type;
        public readonly Type ElementType;
        public readonly Type NullableType;
        public readonly bool IsReflected;
        public readonly string UnsupportedReason;
        readonly ConstructorInfo constructor;
        readonly bool canConstruct;

        public bool HasParameterlessConstructor => constructor != null;

        public ArgumentValueType(Type type)
        {
            Type = type;
            if (type.IsByRef || type.IsPointer || type.ContainsGenericParameters || typeof(Delegate).IsAssignableFrom(type)) return;
            if (type.IsArray && type.GetArrayRank() != 1)
            {
                UnsupportedReason = $"Arguments of type {type.Name} cannot be edited. Multidimensional arrays are not supported.";
                return;
            }
            var nullableType = Nullable.GetUnderlyingType(type);
            if (nullableType != null && (ValueFields.HasDedicatedField(nullableType) || TypeLayout.IsNestedCandidate(nullableType)))
                NullableType = nullableType;
            ElementType = TypeLayout.GetElementType(type);
            IsReflected = !ValueFields.HasDedicatedField(type) &&
                (NullableType != null || ElementType != null || TypeLayout.IsNestedCandidate(type));
            canConstruct = IsReflected;
            if (canConstruct && !type.IsValueType && !type.IsArray && !type.IsAbstract && !type.IsInterface)
                constructor = type.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, System.Type.EmptyTypes, null);
        }

        public object CreateValue(out string error)
        {
            error = UnsupportedReason;
            if (Type.IsValueType) return Activator.CreateInstance(Type);
            if (Type == typeof(string)) return string.Empty;
            if (!canConstruct) return null;
            if (ElementType != null && Type.IsArray) return Array.CreateInstance(ElementType, 0);
            if (constructor == null)
            {
                error = $"Cannot create {Type.Name}: no parameterless constructor or the type is abstract.";
                return null;
            }

            try
            {
                return constructor.Invoke(null);
            }
            catch (TargetInvocationException exception)
            {

                if (exception.InnerException is ExitGUIException) throw;
                error = $"Cannot create {Type.Name}: {exception.InnerException?.Message ?? exception.Message}";
                return null;
            }
        }
    }
}

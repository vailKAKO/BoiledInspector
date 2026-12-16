using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    public abstract class AttributeDrawer
    {
        internal Attribute AttributeObject;

        public virtual int Order => 0;

        public virtual bool CanDraw(InspectorMember member) => true;

        public abstract VisualElement CreateElement(InspectorMember member);
    }

    public abstract class AttributeDrawer<TAttribute> : AttributeDrawer where TAttribute : Attribute
    {
        protected TAttribute Attribute => (TAttribute)AttributeObject;
    }

    public abstract class AttributeDecorator
    {
        internal Attribute AttributeObject;

        public virtual int Order => 0;

        public abstract void Decorate(InspectorMember member, VisualElement content);
    }

    public abstract class AttributeDecorator<TAttribute> : AttributeDecorator where TAttribute : Attribute
    {
        protected TAttribute Attribute => (TAttribute)AttributeObject;
    }

    internal sealed class ExtensionBinding
    {
        public readonly Attribute Attribute;
        public readonly int Order;
        public readonly int Index;
        readonly ExtensionRegistry.Factory factory;

        public ExtensionBinding(ExtensionRegistry.Factory factory, Attribute attribute, int index, bool decorator)
        {
            this.factory = factory;
            Attribute = attribute;
            Index = index;
            Order = decorator ? CreateDecorator().Order : CreateDrawer().Order;
        }

        public Type Type => factory.Type;

        public AttributeDrawer CreateDrawer()
        {
            var drawer = (AttributeDrawer)factory.Create();
            drawer.AttributeObject = Attribute;
            return drawer;
        }

        public AttributeDecorator CreateDecorator()
        {
            var decorator = (AttributeDecorator)factory.Create();
            decorator.AttributeObject = Attribute;
            return decorator;
        }
    }

    internal static class ExtensionRegistry
    {
        static Dictionary<Type, List<Factory>> drawers;
        static Dictionary<Type, List<Factory>> decorators;
        static Dictionary<Type, List<Factory>> groupDrawers;
        static Dictionary<Type, List<Type>> invalidConstructors;
        static readonly HashSet<(Type Type, string Phase)> reportedFailures = new HashSet<(Type, string)>();

        public static bool Handles(Type attributeType)
        {
            if (drawers == null) Build();
            return drawers.ContainsKey(attributeType) || decorators.ContainsKey(attributeType);
        }

        public static ExtensionBinding[] BindDrawers(Attribute[] attributes) => Bind(attributes, false);
        public static ExtensionBinding[] BindDecorators(Attribute[] attributes) => Bind(attributes, true);

        static ExtensionBinding[] Bind(Attribute[] attributes, bool decorator)
        {
            if (drawers == null) Build();
            var registry = decorator ? decorators : drawers;
            List<ExtensionBinding> bindings = null;
            for (var index = 0; index < attributes.Length; index++)
            {
                var attribute = attributes[index];
                var attributeType = attribute.GetType();
                ReportInvalidConstructors(attributeType);
                if (!registry.TryGetValue(attributeType, out var factories)) continue;
                foreach (var factory in factories)
                {
                    try
                    {
                        var binding = new ExtensionBinding(factory, attribute, index, decorator);
                        (bindings ??= new List<ExtensionBinding>()).Add(binding);
                    }
                    catch (Exception exception) when (CanIsolate(exception))
                    {
                        ReportFailure(factory.Type, "registration", exception);
                    }
                }
            }

            if (bindings == null) return Array.Empty<ExtensionBinding>();
            bindings.Sort((a, b) =>
            {
                var order = a.Order.CompareTo(b.Order);
                if (order != 0) return order;
                var index = a.Index.CompareTo(b.Index);
                return index != 0 ? index : string.CompareOrdinal(a.Type.AssemblyQualifiedName, b.Type.AssemblyQualifiedName);
            });
            return bindings.ToArray();
        }

        public static AttributeGroupDrawer CreateGroupDrawer(PropertyGroupAttribute attribute)
        {
            if (groupDrawers == null) Build();
            var attributeType = attribute.GetType();
            ReportInvalidConstructors(attributeType);
            if (!groupDrawers.TryGetValue(attributeType, out var factories)) return null;
            foreach (var factory in factories)
            {
                try
                {
                    var drawer = (AttributeGroupDrawer)factory.Create();
                    drawer.AttributeObject = attribute;
                    return drawer;
                }
                catch (Exception exception) when (CanIsolate(exception))
                {
                    ReportFailure(factory.Type, "group construction", exception);
                }
            }

            return null;
        }

        internal static bool CanIsolate(Exception exception)
        {
            while (exception is TargetInvocationException { InnerException: { } inner }) exception = inner;
            return !(exception is ExitGUIException || exception is OperationCanceledException || exception is OutOfMemoryException ||
                exception is StackOverflowException || exception is AccessViolationException ||
                exception is AppDomainUnloadedException || exception is System.Threading.ThreadAbortException);
        }

        internal static void ReportFailure(Type type, string phase, Exception exception)
        {
            if (!reportedFailures.Add((type, phase))) return;
            Debug.LogWarning($"BoiledInspector skipped extension {type.FullName} at {phase}: {exception}");
        }

        static void ReportInvalidConstructors(Type attributeType)
        {
            if (!invalidConstructors.TryGetValue(attributeType, out var types)) return;
            foreach (var type in types)
                if (reportedFailures.Add((type, "constructor lookup")))
                    Debug.LogWarning($"BoiledInspector skipped extension {type.FullName} at constructor lookup: it needs a parameterless constructor.");
        }

        static void Build()
        {
            invalidConstructors = new Dictionary<Type, List<Type>>();
            drawers = Collect(typeof(AttributeDrawer), typeof(AttributeDrawer<>));
            decorators = Collect(typeof(AttributeDecorator), typeof(AttributeDecorator<>));
            groupDrawers = Collect(typeof(AttributeGroupDrawer), typeof(AttributeGroupDrawer<>));
        }

        static Dictionary<Type, List<Factory>> Collect(Type baseType, Type genericBase)
        {
            var result = new Dictionary<Type, List<Factory>>();
            foreach (var type in TypeCache.GetTypesDerivedFrom(baseType))
            {
                if (type.IsAbstract || type.IsGenericTypeDefinition) continue;
                for (var current = type.BaseType; current != null; current = current.BaseType)
                {
                    if (!current.IsGenericType || current.GetGenericTypeDefinition() != genericBase) continue;
                    var attributeType = current.GetGenericArguments()[0];
                    var constructor = type.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                    if (constructor == null)
                    {

                        if (!invalidConstructors.TryGetValue(attributeType, out var types)) invalidConstructors[attributeType] = types = new List<Type>();
                        types.Add(type);
                        break;
                    }

                    if (!result.TryGetValue(attributeType, out var factories)) result[attributeType] = factories = new List<Factory>();
                    factories.Add(new Factory(type, constructor));
                    break;
                }
            }

            return result;
        }

        internal sealed class Factory
        {
            public readonly Type Type;
            readonly ConstructorInfo constructor;
            Func<object> create;

            public Factory(Type type, ConstructorInfo constructor)
            {
                Type = type;
                this.constructor = constructor;
            }

            public object Create() => (create ??= Expression.Lambda<Func<object>>(Expression.New(constructor)).Compile())();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;

namespace BoiledInspector.Editor
{

    public abstract class AttributeProcessor
    {

        public abstract bool CanProcess(Type parentType);

        public virtual void ProcessChildMemberAttributes(Type parentType, MemberInfo member, List<Attribute> attributes)
        {
        }

        public virtual void ProcessSelfAttributes(Type type, List<Attribute> attributes)
        {
        }
    }

    public abstract class AttributeProcessor<T> : AttributeProcessor
    {
        public sealed override bool CanProcess(Type parentType) => typeof(T).IsAssignableFrom(parentType);
    }

    internal static class AttributeProcessorRegistry
    {
        static AttributeProcessor[] processors;

        public static void Collect(Type parentType, List<AttributeProcessor> result)
        {
            processors ??= CreateAll();
            foreach (var processor in processors)
                if (processor.CanProcess(parentType)) result.Add(processor);
        }

        static AttributeProcessor[] CreateAll()
        {
            var types = TypeCache.GetTypesDerivedFrom<AttributeProcessor>();
            var result = new List<AttributeProcessor>(types.Count);
            foreach (var type in types)
            {
                if (type.IsAbstract || type.IsGenericTypeDefinition) continue;
                result.Add((AttributeProcessor)Activator.CreateInstance(type, true));
            }

            return result.ToArray();
        }
    }
}

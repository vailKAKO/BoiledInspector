using System;
using System.Collections.Generic;
using System.Reflection;

namespace BoiledInspector.Editor
{
    internal sealed partial class TypeLayout
    {
        readonly Dictionary<(string, Type), MethodInfo> collectionCallbacks = new Dictionary<(string, Type), MethodInfo>();

        internal MethodInfo CollectionCallback(string name, Type argument)
        {
            if (string.IsNullOrEmpty(name) || name[0] == '@') return null;
            var key = (name, argument);
            if (collectionCallbacks.TryGetValue(key, out var cached)) return cached;
            MethodInfo result = null;
            for (var current = Type; current != null && result == null; current = current.BaseType)
            {
                foreach (var method in current.GetMethods(Declared))
                {
                    if (method.Name != name || method.IsGenericMethod || method.ReturnType != typeof(void)) continue;
                    var parameters = method.GetParameters();
                    if (parameters.Length == 1 && parameters[0].ParameterType == argument)
                    {
                        result = method;
                        break;
                    }
                }
            }
            collectionCallbacks.Add(key, result);
            return result;
        }
    }
}

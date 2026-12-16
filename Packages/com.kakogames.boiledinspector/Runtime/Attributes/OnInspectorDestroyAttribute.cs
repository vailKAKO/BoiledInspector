using System;
using System.Diagnostics;

namespace BoiledInspector
{

    [AttributeUsage(AttributeTargets.Method, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class OnInspectorDestroyAttribute : BoiledInspectorAttribute
    {
    }
}

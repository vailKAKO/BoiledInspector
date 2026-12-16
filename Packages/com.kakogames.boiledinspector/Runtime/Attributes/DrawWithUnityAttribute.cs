using System;
using System.Diagnostics;

namespace BoiledInspector
{

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Field, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public sealed class DrawWithUnityAttribute : BoiledInspectorAttribute
    {
    }
}

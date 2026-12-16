using System;
using System.Diagnostics;

namespace BoiledInspector
{

    [AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = true)]
    [Conditional("UNITY_EDITOR")]
    public class RequiredInAttribute : BoiledInspectorAttribute
    {

        public PrefabKind PrefabKind;

        public string ErrorMessage;

        public RequiredInAttribute(PrefabKind kind) => PrefabKind = kind;
    }
}

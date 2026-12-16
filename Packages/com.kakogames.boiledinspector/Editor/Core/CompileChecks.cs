using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;

namespace BoiledInspector.Editor
{

    internal static class CompileChecks
    {
        public const string Symbol = "BOILEDINSPECTOR_COMPILE_CHECKS";

        static NamedBuildTarget ActiveTarget => NamedBuildTarget.FromBuildTargetGroup(BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget));

        public static bool IsOn => Contains(PlayerSettings.GetScriptingDefineSymbols(ActiveTarget), Symbol);

        public static string TargetName => ActiveTarget.TargetName;

        public static void Set(bool on)
        {
            var target = ActiveTarget;
            var current = PlayerSettings.GetScriptingDefineSymbols(target);
            var next = WithSymbol(current, Symbol, on);
            if (!string.Equals(next, current, StringComparison.Ordinal)) PlayerSettings.SetScriptingDefineSymbols(target, next);
        }

        internal static string WithSymbol(string defines, string symbol, bool on)
        {
            var kept = new List<string>();
            foreach (var part in (defines ?? string.Empty).Split(';'))
            {
                var name = part.Trim();
                if (name.Length > 0 && !string.Equals(name, symbol, StringComparison.Ordinal)) kept.Add(name);
            }

            if (on) kept.Add(symbol);
            return string.Join(";", kept);
        }

        static bool Contains(string defines, string symbol)
        {
            foreach (var part in (defines ?? string.Empty).Split(';'))
                if (string.Equals(part.Trim(), symbol, StringComparison.Ordinal)) return true;
            return false;
        }
    }
}

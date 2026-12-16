#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using UnityEditor;

namespace BoiledInspector
{

    internal static class EditorChangeTracking
    {
        static readonly Dictionary<Type, Func<object, int>> Counters = new Dictionary<Type, Func<object, int>>();
        static readonly MethodInfo GenericCountMethod = typeof(EditorChangeTracking).GetMethod(nameof(GenericCount), BindingFlags.Static | BindingFlags.NonPublic);

        static int mainThread;
        static volatile bool playing;
        static int epoch;

        [InitializeOnLoadMethod]
        static void Initialize()
        {
            mainThread = Thread.CurrentThread.ManagedThreadId;
            playing = EditorApplication.isPlayingOrWillChangePlaymode;

            Undo.willFlushUndoRecord += Advance;
            AssemblyReloadEvents.beforeAssemblyReload += Advance;
            EditorApplication.playModeStateChanged += change =>
            {
                playing = change != PlayModeStateChange.EnteredEditMode;
                Advance();
            };
        }

        public static int Epoch => Volatile.Read(ref epoch);

        public static bool CanReuse => IsMainThread && !playing && !BuildPipeline.isBuildingPlayer;

        internal static bool IsMainThread => Thread.CurrentThread.ManagedThreadId == mainThread;

        public static int CountOf(object value)
        {
            if (value == null) return -1;
            if (value is ICollection collection) return collection.Count;
            var counter = CounterOf(value.GetType());
            return counter != null ? counter(value) : -2;
        }

        static Func<object, int> CounterOf(Type type)
        {
            if (Counters.TryGetValue(type, out var counter)) return counter;
            foreach (var implemented in type.GetInterfaces())
            {
                if (!implemented.IsGenericType || implemented.GetGenericTypeDefinition() != typeof(ICollection<>)) continue;
                counter = (Func<object, int>)Delegate.CreateDelegate(typeof(Func<object, int>), GenericCountMethod.MakeGenericMethod(implemented.GetGenericArguments()[0]));
                break;
            }

            Counters[type] = counter;
            return counter;
        }

        static int GenericCount<T>(object collection) => ((ICollection<T>)collection).Count;

        static void Advance() => Interlocked.Increment(ref epoch);
    }
}
#endif

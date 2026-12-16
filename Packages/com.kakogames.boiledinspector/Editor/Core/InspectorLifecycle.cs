using System;
using System.Collections.Generic;
using Object = UnityEngine.Object;

namespace BoiledInspector.Editor
{

    internal readonly struct InspectorLifecycle : IDisposable
    {
        internal enum Phase { Initialize, Detach, Disable, Destroy }

        static readonly List<InspectorLifecycle> ActiveTargetPhases = new List<InspectorLifecycle>(4);
        readonly Object target;
        readonly Phase phase;

        internal bool Entered { get; }

        internal InspectorLifecycle(Object target, Phase phase)
        {
            this.target = target;
            this.phase = phase;
            Entered = false;
            if (target == null) return;
            for (var i = 0; i < ActiveTargetPhases.Count; i++)
                if (ActiveTargetPhases[i].phase == phase && ReferenceEquals(ActiveTargetPhases[i].target, target)) return;
            Entered = true;
            ActiveTargetPhases.Add(this);
        }

        public void Dispose()
        {
            if (Entered) ActiveTargetPhases.RemoveAt(ActiveTargetPhases.Count - 1);
        }
    }
}

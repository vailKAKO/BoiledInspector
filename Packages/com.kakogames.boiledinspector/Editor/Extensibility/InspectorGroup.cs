using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    public sealed class InspectorGroup
    {
        readonly GroupNode node;
        readonly BuildScope scope;

        internal InspectorGroup(GroupNode node, in BuildScope scope)
        {
            this.node = node;
            this.scope = scope;
        }

        public string Name => node.Name;

        public string Path => node.Path;

        public SerializedObject SerializedObject => scope.Tree.SerializedObject;

        public IReadOnlyList<UnityEngine.Object> Targets => scope.Tree.Targets;

        public int ListIndex => scope.ListIndex;

        public object GetOwner(int targetIndex = 0) => scope.Owner.Get(targetIndex);

        public void AddUpdater(VisualElement owner, Action update) => scope.Tree.AddUpdater(owner, update);
    }
}

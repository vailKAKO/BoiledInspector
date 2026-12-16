using UnityEngine;

namespace BoiledInspector
{

    public enum HierarchyDecorationKind { Header, Separator }

    public enum HierarchyHeaderAlignment { Left, Center, Right }

    [DisallowMultipleComponent, AddComponentMenu("BoiledInspector/Hierarchy Decoration")]
    public sealed class HierarchyDecoration : MonoBehaviour
    {
        [SerializeField] HierarchyDecorationKind kind;
        [SerializeField] Color color = new Color(0.22f, 0.38f, 0.55f, 1f);
        [SerializeField] Color textColor = Color.white;
        [SerializeField] HierarchyHeaderAlignment alignment = HierarchyHeaderAlignment.Left;

        public HierarchyDecorationKind Kind { get => kind; set => kind = value; }
        public Color Color { get => color; set => color = value; }
        public Color TextColor { get => textColor; set => textColor = value; }
        public HierarchyHeaderAlignment Alignment { get => alignment; set => alignment = value; }

#if UNITY_EDITOR
        void OnValidate() => UnityEditor.EditorApplication.RepaintHierarchyWindow();
#endif
    }
}

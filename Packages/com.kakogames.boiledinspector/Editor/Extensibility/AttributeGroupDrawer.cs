using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    public abstract class AttributeGroupDrawer
    {
        internal PropertyGroupAttribute AttributeObject;

        public abstract VisualElement CreateElement(InspectorGroup group, out VisualElement content);
    }

    public abstract class AttributeGroupDrawer<TAttribute> : AttributeGroupDrawer where TAttribute : PropertyGroupAttribute
    {

        protected TAttribute Attribute => (TAttribute)AttributeObject;
    }
}

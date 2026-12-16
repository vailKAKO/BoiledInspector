using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal sealed class InspectorMessageBox : HelpBox
    {
        public InspectorMessageBox(string text, HelpBoxMessageType type) : base(text, type)
        {
            AddToClassList("ki-infobox");
            AddToClassList(type == HelpBoxMessageType.Error ? "ki-infobox--error"
                : type == HelpBoxMessageType.Warning ? "ki-infobox--warn" : "ki-infobox--info");
        }
    }
}

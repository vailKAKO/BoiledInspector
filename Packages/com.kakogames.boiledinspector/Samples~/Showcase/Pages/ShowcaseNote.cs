using UnityEngine;

namespace BoiledInspector.Samples
{

    public sealed class ShowcaseNote : ScriptableObject
    {
        public string heading = "A note";
        [MultiLineProperty(3)] public string body = "Edited in place through [InlineEditor].";
        [HideInInlineEditors] public string hiddenWhenInlined = "HideInInlineEditors: only in this asset's own inspector";
        [ShowInInlineEditors] public string onlyWhenInlined = "ShowInInlineEditors: only inside an inline editor";
        [DisableInInlineEditors] public string author = "Edit the author in this asset's own inspector";
    }
}

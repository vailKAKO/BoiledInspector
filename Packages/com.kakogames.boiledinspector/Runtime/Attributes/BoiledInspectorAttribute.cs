using System;

namespace BoiledInspector
{

    public abstract class BoiledInspectorAttribute : Attribute
    {
    }

    public enum InfoMessageType
    {
        None,
        Info,
        Warning,
        Error,
    }

    public enum TitleAlignments
    {
        Left,
        Centered,
        Right,
        Split,
    }

    public enum ButtonSizes
    {
        Small = 0,
        Medium = 22,
        Large = 31,
        Gigantic = 62,
    }
}

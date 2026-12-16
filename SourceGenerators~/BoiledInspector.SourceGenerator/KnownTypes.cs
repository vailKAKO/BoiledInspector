using Microsoft.CodeAnalysis;

namespace BoiledInspector.SourceGenerator
{

    internal readonly struct KnownTypes
    {
        public const string FieldAttributeName = "BoiledInspector.KSerializeFieldAttribute";

        public readonly INamedTypeSymbol FieldAttribute;
        public readonly INamedTypeSymbol Data;
        public readonly INamedTypeSymbol Owner;
        public readonly INamedTypeSymbol Receiver;
        public readonly INamedTypeSymbol UnityObject;
        public readonly INamedTypeSymbol Serializable;

        public KnownTypes(Compilation compilation)
        {
            FieldAttribute = compilation.GetTypeByMetadataName(FieldAttributeName);
            Data = compilation.GetTypeByMetadataName("BoiledInspector.KSerializedData");
            Owner = compilation.GetTypeByMetadataName("BoiledInspector.IKSerializedOwner");
            Receiver = compilation.GetTypeByMetadataName("UnityEngine.ISerializationCallbackReceiver");
            UnityObject = compilation.GetTypeByMetadataName("UnityEngine.Object");
            Serializable = compilation.GetTypeByMetadataName("System.SerializableAttribute");
        }

        public bool Complete => FieldAttribute != null && Data != null && Owner != null && Receiver != null && UnityObject != null && Serializable != null;
    }
}

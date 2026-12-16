using Microsoft.CodeAnalysis;

namespace BoiledInspector.SourceGenerator
{

    internal static class Diagnostics
    {
        const string Category = "BoiledInspector";

        public static readonly DiagnosticDescriptor NotPartial = new DiagnosticDescriptor(
            "KI0001",
            "A class with [KSerializeField] fields must be partial",
            "'{0}' has [KSerializeField] fields, but BoiledInspector can add the code that saves them only to a partial class. Add 'partial' to the declaration of {1}.",
            Category,
            DiagnosticSeverity.Error,
            true,
            "BoiledInspector's source generator gives a partial class with [KSerializeField] fields the serialization callbacks that save them; a Unity " +
            "object has no other way to save them. A class nested in another needs every class around it to be partial as well.");

        public static readonly DiagnosticDescriptor ReceivesCallbacks = new DiagnosticDescriptor(
            "KI0002",
            "A class with [KSerializeField] fields implements ISerializationCallbackReceiver",
            "'{0}' implements ISerializationCallbackReceiver{1}, so BoiledInspector cannot add the callbacks that save its [KSerializeField] fields. " +
            "Keep a [SerializeField] KSerializedData field and call KSerialization.Save from OnBeforeSerialize and KSerialization.Load from OnAfterDeserialize.",
            Category,
            DiagnosticSeverity.Error,
            true,
            "Generated callbacks would take the place of the ones the class has, and those would no longer run.");

        public static readonly DiagnosticDescriptor InheritsCallbacks = new DiagnosticDescriptor(
            "KI0003",
            "A class with [KSerializeField] fields inherits ISerializationCallbackReceiver from another assembly",
            "'{0}' has [KSerializeField] fields and inherits ISerializationCallbackReceiver from '{1}', so BoiledInspector adds nothing. " +
            "The fields are saved only if '{1}' calls KSerialization.Save and KSerialization.Load. If it does, let it implement BoiledInspector.IKSerializedOwner to say so.",
            Category,
            DiagnosticSeverity.Warning,
            true,
            "Generated callbacks would take the place of the base class's, and those would no longer run.");

        public static readonly DiagnosticDescriptor NameTaken = new DiagnosticDescriptor(
            "KI0004",
            "A class with [KSerializeField] fields has a member with a name the generated code needs",
            "'{0}' has a member named '{1}', a name the code BoiledInspector adds to save its [KSerializeField] fields declares itself. Rename that member{2}.",
            Category,
            DiagnosticSeverity.Error,
            true,
            "The generated field keeps the name kSerializedData, the one KSerializedMonoBehaviour and KSerializedScriptableObject use, " +
            "so that a class that stops deriving from them and becomes partial keeps the data it saved.");
    }
}

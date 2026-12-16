using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using NUnit.Framework;

namespace BoiledInspector.SourceGenerator.Tests
{
    public sealed class NotSavedInPlaceAnalyzerTests
    {

        static Dictionary<string, string> Reported(string source, params MetadataReference[] references)
        {
            var reported = new Dictionary<string, string>();
            foreach (var diagnostic in GeneratorHarness.Run(source, references).Analyze())
            {
                Assert.AreEqual("KI0005", diagnostic.Id);
                Assert.AreEqual(DiagnosticSeverity.Error, diagnostic.Severity);
                var location = diagnostic.Location;
                reported.Add(location.SourceTree.GetText().ToString(location.SourceSpan), diagnostic.GetMessage());
            }

            return reported;
        }

        const string Item = @"
[Serializable]
public class Item
{
    [KSerializeField, NonSerialized] public HashSet<int> marks;
}
";

        [Test]
        public void AFieldOfAUnityObjectThatHoldsAValueNothingSavesIsAnErrorThatSaysWhatToDo()
        {
            var reported = Reported(Item + @"
public partial class Shop : MonoBehaviour
{
    public Item item;
    [SerializeField] Item[] items;
    [SerializeField] protected List<Item> list;
    [field: SerializeField] public Item Property { get; set; }
}");

            CollectionAssert.AreEquivalent(new[] { "item", "items", "list", "Property" }, reported.Keys);
            Assert.AreEqual(
                "Unity serializes 'Shop.item' in place, but nothing saves the [KSerializeField] fields of its 'Item': declare 'Item' partial so that BoiledInspector " +
                "adds the code that saves them. Or mark 'Shop.item' [KSerializeField, NonSerialized], and the object that holds it saves the whole value.",
                reported["item"]);
        }

        [Test]
        public void EachCauseGetsItsOwnAdvice()
        {
            var reported = Reported(@"
public class Outer
{
    [Serializable]
    public partial class Inner { [KSerializeField, NonSerialized] public HashSet<int> marks; }
}

[Serializable]
public struct Cell { [KSerializeField, NonSerialized] public HashSet<int> marks; }

[Serializable]
public partial class Callbacks : ISerializationCallbackReceiver
{
    [KSerializeField, NonSerialized] public HashSet<int> marks;
    public void OnBeforeSerialize() { }
    public void OnAfterDeserialize() { }
}

[Serializable]
public partial class Named
{
    public int kSerializedData;
    [KSerializeField, NonSerialized] public HashSet<int> marks;
}

[Serializable]
public class Base { [KSerializeField, NonSerialized] public HashSet<int> marks; }

[Serializable]
public class Derived : Base { }

public class Shop : KSerializedMonoBehaviour
{
    public Outer.Inner inner;
    public Cell cell;
    public Callbacks callbacks;
    public Named named;
    public Derived derived;
}");

            StringAssert.Contains(": declare 'Outer' partial so that BoiledInspector adds the code that saves them.", reported["inner"]);
            StringAssert.Contains(": 'Cell' is a struct, which BoiledInspector cannot add the code that saves them to; make it a partial class.", reported["cell"]);
            StringAssert.Contains(": 'Callbacks' receives Unity's serialization callbacks itself, so keep a [SerializeField] KSerializedData field in 'Callbacks' " +
                                  "and call KSerialization.Save and KSerialization.Load from those callbacks.", reported["callbacks"]);
            StringAssert.Contains(": rename the member 'kSerializedData' of 'Named' so that BoiledInspector can add the code that saves them.", reported["named"]);
            StringAssert.Contains("nothing saves the [KSerializeField] fields of its 'Derived': declare 'Base' partial", reported["derived"],
                "Inherited fields: the advice names the class that declares them");
            Assert.AreEqual(5, reported.Count);
        }

        [Test]
        public void AFieldOfASerializableClassReachedThroughUnitysSerializationIsAnErrorTooAtAnyDepth()
        {
            var reported = Reported(Item + @"
[Serializable]
public class BoxBase { public Item inBase; }

[Serializable]
public class Box : BoxBase { public Item item; }

[Serializable]
public class Crate { public Box[] boxes; }

public class Shop : MonoBehaviour
{
    public List<Crate> crates;
}");

            CollectionAssert.AreEquivalent(new[] { "item", "inBase" }, reported.Keys);
            StringAssert.StartsWith("Unity serializes 'Box.item' in place", reported["item"]);
        }

        [Test]
        public void AFieldReachedOnlyThroughAKSerializeFieldValueOrNotAtAllIsNoError()
        {
            var reported = Reported(Item + @"
[Serializable]
public class Box { public Item item; }

[Serializable]
public class Unused { public Item item; }

public partial class Shop : MonoBehaviour
{
    [KSerializeField, NonSerialized] Box box;
    [KSerializeField, NonSerialized] Item item;
}");

            Assert.IsEmpty(reported, "Box is saved in Shop's JSON, item and all; Unused is reached by nothing here");
        }

        [Test]
        public void FieldsUnityDoesNotSerializeAndValuesThatSaveThemselvesAreNoError()
        {
            var reported = Reported(Item + @"
[Serializable]
public partial class Generated { [KSerializeField, NonSerialized] public HashSet<int> marks; }

[Serializable]
public class HandWritten : ISerializationCallbackReceiver
{
    [SerializeField] KSerializedData data;
    [KSerializeField, NonSerialized] public HashSet<int> marks;
    void ISerializationCallbackReceiver.OnBeforeSerialize() => KSerialization.Save(this, ref data);
    void ISerializationCallbackReceiver.OnAfterDeserialize() => KSerialization.Load(this, in data);
}

[Serializable]
public class Marked : IKSerializedOwner { [KSerializeField, NonSerialized] public HashSet<int> marks; }

[Serializable]
public class Plain { public int number; }

public class NotSerializable { [KSerializeField] public HashSet<int> marks; }

public class Shop : MonoBehaviour
{
    [NonSerialized] public Item skipped;
    public static Item shared;
    public readonly Item fixedOne = new Item();
    Item hidden;
    public Generated generated;
    public HandWritten handWritten;
    public Marked marked;
    public Plain plain;
    public NotSerializable notSerializable;
}");

            Assert.IsEmpty(reported);
        }

        [Test]
        public void ASerializeReferenceFieldIsAnErrorOnlyWhenItsTypeIsSealed()
        {
            var reported = Reported(Item + @"
public interface IThing { }

[Serializable]
public sealed class SealedItem : IThing { [KSerializeField, NonSerialized] public HashSet<int> marks; }

[Serializable]
public abstract class AbstractItem { [KSerializeField, NonSerialized] public HashSet<int> marks; }

public class Shop : MonoBehaviour
{
    [SerializeReference] IThing thing;
    [SerializeReference] AbstractItem abstractItem;
    [SerializeReference] Item openItem;
    [SerializeReference] SealedItem sealedItem;
}");

            CollectionAssert.AreEquivalent(new[] { "sealedItem" }, reported.Keys);
        }

        [Test]
        public void ValuesFromAnotherAssemblyAreJudgedByWhatItsMetadataShows()
        {
            var library = GeneratorHarness.Library("Items", @"
[Serializable]
public class Plain { [KSerializeField, NonSerialized] public HashSet<int> marks; }

[Serializable]
public partial class Generated { [KSerializeField, NonSerialized] public HashSet<int> marks; }

[Serializable]
public class HandWritten : ISerializationCallbackReceiver
{
    [SerializeField] KSerializedData data;
    [KSerializeField, NonSerialized] public HashSet<int> marks;
    void ISerializationCallbackReceiver.OnBeforeSerialize() => KSerialization.Save(this, ref data);
    void ISerializationCallbackReceiver.OnAfterDeserialize() => KSerialization.Load(this, in data);
}

[Serializable]
public class PrivateOnly { [KSerializeField, NonSerialized] HashSet<int> marks; }");

            var reported = Reported(@"
public class Shop : MonoBehaviour
{
    public Plain plain;
    public Generated generated;
    public HandWritten handWritten;
    public PrivateOnly privateOnly;
}", library);

            CollectionAssert.AreEquivalent(new[] { "plain" }, reported.Keys);
            StringAssert.Contains(": declare 'Plain' partial in its assembly so that BoiledInspector adds the code that saves them.", reported["plain"]);
        }

        [Test]
        public void AValueWhoseKSerializeFieldsUnitySavesItselfIsNoError()
        {
            var reported = Reported(@"
public interface IThing { }

[Serializable]
public class Item { [KSerializeField] public int score; }

[Serializable]
public class Hidden { [KSerializeField, SerializeField] int score; }

[Serializable]
public class Listed { [KSerializeField] public List<int> scores; [KSerializeField] public string[] names; }

[Serializable]
public class Referenced { [KSerializeField, SerializeReference] public IThing thing; }

public class Host : ScriptableObject
{
    public Item item;
    public Hidden hidden;
    public Listed listed;
    public Referenced referenced;
}");

            Assert.IsEmpty(reported);
        }

        [TestCase("[KSerializeField, NonSerialized] public int value;")]
        [TestCase("[KSerializeField, SerializeReference, NonSerialized] public Shape value;")]
        [TestCase("[KSerializeField, NonSerialized, SerializeReference] public Shape value;")]
        [TestCase("[KSerializeField] int value;")]
        [TestCase("[KSerializeField] public Dictionary<string, int> value;")]
        [TestCase("[KSerializeField] public HashSet<int> value;")]
        [TestCase("[KSerializeField] public int? value;")]
        [TestCase("[KSerializeField] public (int, string) value;")]
        [TestCase("[KSerializeField] public Tuple<int, string> value;")]
        [TestCase("[KSerializeField] public Action value;")]
        [TestCase("[KSerializeField] public int[,] value;")]
        [TestCase("[KSerializeField] public int[][] value;")]
        [TestCase("[KSerializeField] public List<List<int>> value;")]
        [TestCase("[KSerializeField] public List<int[]> value;")]
        [TestCase("[KSerializeField] public List<int?> value;")]
        [TestCase("[KSerializeField] public IComparable value;")]
        [TestCase("[KSerializeField] public Shape value;")]
        [TestCase("[KSerializeField] public object value;")]
        public void AFieldUnityCannotSaveMakesTheValueLost(string field)
        {
            var reported = Reported(@"
public abstract class Shape { }

[Serializable]
public class Item { " + field + @" }

public class Host : ScriptableObject
{
    public Item item;
}");

            CollectionAssert.AreEquivalent(new[] { "item" }, reported.Keys);
        }

        [Test]
        public void ABaseClassOfUnityObjectsIsNotTakenForAnAbstractTypeUnityCannotSave()
        {
            var reported = Reported(@"
public abstract class Unit : MonoBehaviour { }

[Serializable]
public class Item { [KSerializeField] public Unit unit; [KSerializeField] public List<Unit> units; }

public class Host : ScriptableObject
{
    public Item item;
}");

            Assert.IsEmpty(reported, "A field of an abstract Unity object type holds a reference, which Unity saves");
        }

        [Test]
        public void AGenericHolderWhoseFieldIsATypeParameterIsNoError()
        {
            var reported = Reported(Item + @"
[Serializable]
public class Wrapper<T> { public T value; }

public class Shop : MonoBehaviour
{
    public Wrapper<Item> wrapped;
}");

            Assert.IsEmpty(reported, "Which type a type parameter stands for differs per use; no error at its declaration");
        }

        [Test]
        public void ASuppressedFieldIsNotReported()
        {
            var reported = Reported(Item + @"
public class Shop : MonoBehaviour
{
#pragma warning disable KI0005
    public Item kept;
#pragma warning restore KI0005
    public Item reported;
}");

            CollectionAssert.AreEquivalent(new[] { "reported" }, reported.Keys);
        }
    }
}

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

namespace BoiledInspector.SourceGenerator.Tests
{
    public sealed class KSerializationGeneratorTests
    {
        [Test]
        public void APartialMonoBehaviourGetsTheCallbacksTheMarkerAndTheDataField()
        {
            var result = GeneratorHarness.Run(@"
namespace Game
{
    public partial class Enemy : MonoBehaviour
    {
        [KSerializeField, NonSerialized] Dictionary<string, int> loot = new Dictionary<string, int>();
    }
}");

            result.AssertCompiles();
            Assert.AreEqual(1, result.SourceCount);
            Assert.IsTrue(result.SavesItself("Game.Enemy"));
            var source = result.SourceOf("Game.Enemy");
            StringAssert.Contains("global::BoiledInspector.KSerialization.Save(this, ref kSerializedData);", source);
            StringAssert.Contains("global::BoiledInspector.KSerialization.Load(this, in kSerializedData);", source);
            StringAssert.Contains("[global::UnityEngine.SerializeField, global::UnityEngine.HideInInspector]", source);
            StringAssert.Contains("global::BoiledInspector.IKSerializedOwner", source);
        }

        [Test]
        public void AScriptableObjectAClassWithAnotherBaseAndSerializableClassesGetTheCallbacks()
        {
            var result = GeneratorHarness.Run(@"
public class SomeOtherBase : MonoBehaviour { public int health; }

public partial class Boss : SomeOtherBase
{
    [KSerializeField, NonSerialized] HashSet<string> phases;
}

public partial class Settings : ScriptableObject
{
    [KSerializeField, NonSerialized] (int width, int height)? size;
}

[Serializable]
public partial class Loot
{
    [KSerializeField, NonSerialized] Dictionary<string, int> items;
}

[Serializable]
public sealed partial record Note
{
    [KSerializeField, NonSerialized] HashSet<int> tags;
}");

            result.AssertCompiles();
            Assert.AreEqual(4, result.SourceCount, string.Join(", ", result.HintNames()));
            Assert.IsTrue(result.SavesItself("Boss"));
            Assert.IsTrue(result.SavesItself("Settings"));
            Assert.IsTrue(result.SavesItself("Loot"));
            Assert.IsTrue(result.SavesItself("Note"));
        }

        [Test]
        public void NestedAndGenericClassesGetDeclarationsThatMatchTheirOwn()
        {
            var result = GeneratorHarness.Run(@"
namespace Game.Levels
{
    public static partial class Catalog
    {
        public partial struct Shelf
        {
            [Serializable]
            public partial class Entry<TKey, TValue> where TKey : class
            {
                [KSerializeField, NonSerialized] Dictionary<TKey, TValue> values;
            }
        }
    }

    [Serializable]
    public partial class @event
    {
        [KSerializeField, NonSerialized] int? delay;
    }
}");

            result.AssertCompiles();
            Assert.IsTrue(result.SavesItself("Game.Levels.Catalog+Shelf+Entry`2"));
            Assert.IsTrue(result.SavesItself("Game.Levels.event"));
            StringAssert.Contains("partial class Entry<TKey, TValue>", result.SourceOf("Game.Levels.Catalog.Shelf.Entry_TKey__TValue_"));
        }

        [Test]
        public void AClassInTheGlobalNamespaceWithFieldsInSeveralPartsGetsOneSource()
        {
            var result = GeneratorHarness.Run(@"
public partial class Inventory : MonoBehaviour
{
    [KSerializeField, NonSerialized] Dictionary<string, int> counts;
    [KSerializeField, NonSerialized] HashSet<string> seen;
}

public partial class Inventory
{
    [KSerializeField, NonSerialized] (int, int) slot;
}");

            result.AssertCompiles();
            Assert.AreEqual(1, result.SourceCount);
            Assert.IsTrue(result.SavesItself("Inventory"));
        }

        [Test]
        public void TheHooksCanBeImplementedInTheClass()
        {
            var result = GeneratorHarness.Run(@"
public partial class Enemy : MonoBehaviour
{
    [KSerializeField, NonSerialized] Dictionary<string, int> loot;
    [NonSerialized] public int Saves;
    [NonSerialized] public int Loads;

    partial void OnBeforeKSerialize() => Saves++;
    partial void OnAfterKDeserialize() => Loads++;
}");

            result.AssertCompiles();
        }

        [Test]
        public void AClassThatIsNotPartialIsAnErrorThatSaysWhereToAddPartial()
        {
            var result = GeneratorHarness.Run(@"
public class Enemy : MonoBehaviour
{
    [KSerializeField, NonSerialized] Dictionary<string, int> loot;
}");

            var diagnostic = result.Single();
            Assert.AreEqual("KI0001", diagnostic.Id);
            Assert.AreEqual(DiagnosticSeverity.Error, diagnostic.Severity);
            Assert.AreEqual(
                "'Enemy' has [KSerializeField] fields, but BoiledInspector can add the code that saves them only to a partial class. Add 'partial' to the declaration of 'Enemy'.",
                diagnostic.GetMessage());
            Assert.AreEqual("Enemy", SourceAt(diagnostic));
            Assert.AreEqual(0, result.SourceCount);
        }

        [Test]
        public void AUnityObjectInsideAClassThatIsNotPartialIsAnErrorThatNamesTheOuterClass()
        {
            var result = GeneratorHarness.Run(@"
public class Level : MonoBehaviour
{
    public partial class Wave : ScriptableObject
    {
        [KSerializeField, NonSerialized] HashSet<int> enemies;
    }
}

public class Map
{
    public class Room : ScriptableObject
    {
        [KSerializeField, NonSerialized] HashSet<int> doors;
    }
}");

            var messages = new System.Collections.Generic.List<string>();
            foreach (var diagnostic in result.Run.Results[0].Diagnostics)
            {
                Assert.AreEqual("KI0001", diagnostic.Id);
                messages.Add(diagnostic.GetMessage());
            }

            CollectionAssert.AreEquivalent(new[]
            {
                "'Wave' has [KSerializeField] fields, but BoiledInspector can add the code that saves them only to a partial class. Add 'partial' to the declaration of 'Level'.",
                "'Room' has [KSerializeField] fields, but BoiledInspector can add the code that saves them only to a partial class. Add 'partial' to the declaration of 'Map' and 'Room'.",
            }, messages);
            Assert.AreEqual(0, result.SourceCount);
        }

        [Test]
        public void ASerializableClassThatCannotGetTheCodeGetsNothingAndNoMessage()
        {

            var result = GeneratorHarness.Run(@"
[Serializable]
public sealed class NotPartial
{
    [KSerializeField, NonSerialized] public (int low, int high)? range;
}

[Serializable]
public partial class OwnCallbacks : ISerializationCallbackReceiver
{
    [KSerializeField, NonSerialized] public HashSet<int> seen;
    public void OnBeforeSerialize() { }
    public void OnAfterDeserialize() { }
}

public class Plain : ISerializationCallbackReceiver
{
    void ISerializationCallbackReceiver.OnBeforeSerialize() { }
    void ISerializationCallbackReceiver.OnAfterDeserialize() { }
}

[Serializable]
public partial class InheritedCallbacks : Plain
{
    [KSerializeField, NonSerialized] public HashSet<int> seen;
}

public class Outer
{
    [Serializable]
    public partial class Inner
    {
        [KSerializeField, NonSerialized] public HashSet<int> seen;
    }
}

[Serializable]
public partial class NameTaken
{
    public int kSerializedData;
    [KSerializeField, NonSerialized] public HashSet<int> seen;
}

public partial class Shop : MonoBehaviour
{
    [KSerializeField, NonSerialized] Dictionary<string, NotPartial> items;
    [KSerializeField, NonSerialized] OwnCallbacks visits;
    [KSerializeField, NonSerialized] Outer.Inner inner;
}");

            result.AssertCompiles();
            CollectionAssert.AreEqual(new[] { "Shop.KSerialization.g.cs" }, result.HintNames());
        }

        [Test]
        public void AClassThatImplementsTheCallbacksItselfIsAnErrorThatSaysHowToSaveTheFields()
        {
            var result = GeneratorHarness.Run(@"
public partial class Enemy : MonoBehaviour, ISerializationCallbackReceiver
{
    [KSerializeField, NonSerialized] Dictionary<string, int> loot;
    public void OnBeforeSerialize() { }
    public void OnAfterDeserialize() { }
}");

            var diagnostic = result.Single();
            Assert.AreEqual("KI0002", diagnostic.Id);
            Assert.AreEqual(DiagnosticSeverity.Error, diagnostic.Severity);
            Assert.AreEqual(
                "'Enemy' implements ISerializationCallbackReceiver, so BoiledInspector cannot add the callbacks that save its [KSerializeField] fields. " +
                "Keep a [SerializeField] KSerializedData field and call KSerialization.Save from OnBeforeSerialize and KSerialization.Load from OnAfterDeserialize.",
                diagnostic.GetMessage());
            Assert.AreEqual(0, result.SourceCount);
        }

        [Test]
        public void ABaseClassOfTheSameAssemblyThatImplementsTheCallbacksIsAnErrorThatNamesIt()
        {
            var result = GeneratorHarness.Run(@"
public class Unit : MonoBehaviour, ISerializationCallbackReceiver
{
    void ISerializationCallbackReceiver.OnBeforeSerialize() { }
    void ISerializationCallbackReceiver.OnAfterDeserialize() { }
}

public partial class Enemy : Unit
{
    [KSerializeField, NonSerialized] Dictionary<string, int> loot;
}");

            var diagnostic = result.Single();
            Assert.AreEqual("KI0002", diagnostic.Id);
            StringAssert.StartsWith("'Enemy' implements ISerializationCallbackReceiver through its base class 'Unit', so", diagnostic.GetMessage());
            Assert.AreEqual(0, result.SourceCount);
        }

        [Test]
        public void ABaseClassOfAnotherAssemblyThatImplementsTheCallbacksIsAWarning()
        {

            var library = GeneratorHarness.Library("Units", @"
public class Unit : MonoBehaviour, ISerializationCallbackReceiver
{
    [SerializeField] KSerializedData data;
    void ISerializationCallbackReceiver.OnBeforeSerialize() => KSerialization.Save(this, ref data);
    void ISerializationCallbackReceiver.OnAfterDeserialize() => KSerialization.Load(this, in data);
}");
            var result = GeneratorHarness.Run(@"
public partial class Enemy : Unit
{
    [KSerializeField, NonSerialized] Dictionary<string, int> loot;
}", library);

            var diagnostic = result.Single();
            Assert.AreEqual("KI0003", diagnostic.Id);
            Assert.AreEqual(DiagnosticSeverity.Warning, diagnostic.Severity);
            StringAssert.StartsWith("'Enemy' has [KSerializeField] fields and inherits ISerializationCallbackReceiver from 'Unit', so BoiledInspector adds nothing.", diagnostic.GetMessage());
            Assert.AreEqual(0, result.SourceCount);
        }

        [Test]
        public void AMemberNamedLikeTheGeneratedFieldIsAnErrorThatAsksToRenameIt()
        {
            var result = GeneratorHarness.Run(@"
public partial class Enemy : MonoBehaviour
{
    [KSerializeField, NonSerialized] Dictionary<string, int> loot;
    public int kSerializedData;
}");

            var diagnostic = result.Single();
            Assert.AreEqual("KI0004", diagnostic.Id);
            Assert.AreEqual(DiagnosticSeverity.Error, diagnostic.Severity);
            Assert.AreEqual(
                "'Enemy' has a member named 'kSerializedData', a name the code BoiledInspector adds to save its [KSerializeField] fields declares itself. Rename that member.",
                diagnostic.GetMessage());
            Assert.AreEqual("kSerializedData", SourceAt(diagnostic), "The error points at the member to rename");
            Assert.AreEqual(0, result.SourceCount);
        }

        [Test]
        public void ANameTheGeneratedCodeNeedsInABaseClassOrAsAHookOfAnotherShapeIsAnErrorToo()
        {
            var result = GeneratorHarness.Run(@"
public class Unit : MonoBehaviour
{
    protected string kSerializedData;
}

public partial class Enemy : Unit
{
    [KSerializeField, NonSerialized] Dictionary<string, int> loot;
}

public partial class Boss : MonoBehaviour
{
    [KSerializeField, NonSerialized] Dictionary<string, int> loot;
    protected virtual void OnBeforeKSerialize() { }
}

public partial class Guard : MonoBehaviour
{
    [KSerializeField, NonSerialized] Dictionary<string, int> loot;
    partial void OnAfterKDeserialize();
    partial void OnAfterKDeserialize() { }
}");

            var messages = new System.Collections.Generic.List<string>();
            foreach (var diagnostic in result.Run.Results[0].Diagnostics)
            {
                Assert.AreEqual("KI0004", diagnostic.Id);
                messages.Add(diagnostic.GetMessage());
            }

            CollectionAssert.AreEquivalent(new[]
            {
                "'Enemy' has a member named 'Unit.kSerializedData', a name the code BoiledInspector adds to save its [KSerializeField] fields declares itself. Rename that member.",
                "'Boss' has a member named 'OnBeforeKSerialize', a name the code BoiledInspector adds to save its [KSerializeField] fields declares itself. " +
                "Rename that member, or, to run code around saving, write it as 'partial void OnBeforeKSerialize() { ... }' with no access modifier.",
                "'Guard' has a member named 'OnAfterKDeserialize', a name the code BoiledInspector adds to save its [KSerializeField] fields declares itself. " +
                "Rename that member, or, to run code around saving, write it as 'partial void OnAfterKDeserialize() { ... }' with no access modifier.",
            }, messages);
            Assert.AreEqual(0, result.SourceCount);
        }

        [Test]
        public void ClassesThatSaveTheirFieldsAlreadyAreLeftAsTheyAre()
        {
            var result = GeneratorHarness.Run(@"
public class FromTheBaseClass : KSerializedMonoBehaviour
{
    [KSerializeField, NonSerialized] Dictionary<string, int> loot;
}

public class FromTheOtherBaseClass : KSerializedScriptableObject
{
    [KSerializeField, NonSerialized] Dictionary<string, int> loot;
}

public class HandWritten : MonoBehaviour, ISerializationCallbackReceiver
{
    [SerializeField] KSerializedData data;
    [KSerializeField, NonSerialized] Dictionary<string, int> loot;
    void ISerializationCallbackReceiver.OnBeforeSerialize() => KSerialization.Save(this, ref data);
    void ISerializationCallbackReceiver.OnAfterDeserialize() => KSerialization.Load(this, in data);
}

public class DerivedFromHandWritten : HandWritten
{
    [KSerializeField, NonSerialized] HashSet<int> more;
}

[Serializable]
public class HandWrittenWithoutTheCallbacksYet
{
    [SerializeField] KSerializedData data;
    [KSerializeField, NonSerialized] HashSet<int> values;
}");

            result.AssertCompiles();
            Assert.AreEqual(0, result.SourceCount, string.Join(", ", result.HintNames()));
        }

        [Test]
        public void AClassThatSaysItSavesItsFieldsIsLeftAsItIsAndSoAreClassesDerivedFromIt()
        {
            var library = GeneratorHarness.Library("Units", @"
public class Unit : MonoBehaviour, ISerializationCallbackReceiver, IKSerializedOwner
{
    void ISerializationCallbackReceiver.OnBeforeSerialize() { }
    void ISerializationCallbackReceiver.OnAfterDeserialize() { }
}");
            var result = GeneratorHarness.Run(@"
public class Enemy : Unit
{
    [KSerializeField, NonSerialized] Dictionary<string, int> loot;
}", library);

            result.AssertCompiles();
            Assert.AreEqual(0, result.SourceCount);
        }

        [Test]
        public void ADerivedClassOfAGeneratedBaseInTheSameAssemblyGetsNothingAndNeedNotBePartial()
        {
            var result = GeneratorHarness.Run(@"
public partial class Unit : MonoBehaviour
{
    [KSerializeField, NonSerialized] Dictionary<string, int> stats;
}

public class Enemy : Unit
{
    [KSerializeField, NonSerialized] HashSet<string> loot;
}

public class Boss : Enemy
{
    [KSerializeField, NonSerialized] int? phase;
}");

            result.AssertCompiles();
            CollectionAssert.AreEqual(new[] { "Unit.KSerialization.g.cs" }, result.HintNames());
        }

        [Test]
        public void ADerivedClassOfAGeneratedBaseInAnotherAssemblyGetsNothingAndNeedNotBePartial()
        {
            var library = GeneratorHarness.Library("Units", @"
public partial class Unit : MonoBehaviour
{
    [KSerializeField, NonSerialized] Dictionary<string, int> stats;
}

[Serializable]
public partial class Part
{
    [KSerializeField, NonSerialized] Dictionary<string, int> stats;
}");
            var result = GeneratorHarness.Run(@"
public class Enemy : Unit
{
    [KSerializeField, NonSerialized] HashSet<string> loot;
}

[Serializable]
public class Wheel : Part
{
    [KSerializeField, NonSerialized] HashSet<string> marks;
}", library);

            result.AssertCompiles();
            Assert.AreEqual(0, result.SourceCount);
        }

        [Test]
        public void ClassesUnitySerializesNeitherAsObjectsNorInPlaceAndStructsGetNothing()
        {
            var result = GeneratorHarness.Run(@"
// KSerialization.Save と Load を直接呼ぶだけのクラス。Unity は保存しないので、何も足さない
public sealed class SavedByHand
{
    [KSerializeField] public Dictionary<string, int> values;
}

[Serializable]
public struct Cell
{
    [KSerializeField, NonSerialized] public HashSet<int> marks;
}

public partial class OnlyStatic : MonoBehaviour
{
    [KSerializeField] static Dictionary<string, int> shared;
}

public partial class NoSavedFields : MonoBehaviour
{
    public int plain;
}");

            Assert.AreEqual(0, result.SourceCount, string.Join(", ", result.HintNames()));
            Assert.IsEmpty(result.Run.Results[0].Diagnostics);
        }

        [Test]
        public void AnEditToAnotherFileReusesThePlansAndTheSourceWhileAnEditThatChangesThePlanRedoesIt()
        {
            var enemy = GeneratorHarness.File(@"
public partial class Enemy : MonoBehaviour
{
    [KSerializeField, NonSerialized] Dictionary<string, int> loot;
}");
            var other = GeneratorHarness.File("public class Unrelated { }");
            var compilation = GeneratorHarness.Compile(enemy, other);
            GeneratorDriver driver = CSharpGeneratorDriver.Create(new[] { new KSerializationGenerator().AsSourceGenerator() }, parseOptions: GeneratorHarness.Parse,
                driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, true));
            driver = driver.RunGenerators(compilation);

            var unrelatedEdit = compilation.ReplaceSyntaxTree(other, GeneratorHarness.File("public class Unrelated { public int added; }"));
            var afterUnrelated = driver.RunGenerators(unrelatedEdit).GetRunResult().Results[0];
            CollectionAssert.AreEqual(new[] { "Enemy.KSerialization.g.cs" }, HintNames(afterUnrelated));
            AssertReasons(afterUnrelated.TrackedSteps[KSerializationGenerator.PlansStep], IncrementalStepRunReason.Unchanged, IncrementalStepRunReason.Cached);
            foreach (var output in afterUnrelated.TrackedOutputSteps)
                AssertReasons(output.Value, IncrementalStepRunReason.Unchanged, IncrementalStepRunReason.Cached);

            var classEdit = compilation.ReplaceSyntaxTree(enemy, GeneratorHarness.File(@"
public class Enemy : MonoBehaviour
{
    [KSerializeField, NonSerialized] Dictionary<string, int> loot;
}"));
            var afterClassEdit = driver.RunGenerators(classEdit).GetRunResult().Results[0];
            AssertReasons(afterClassEdit.TrackedSteps[KSerializationGenerator.PlansStep], IncrementalStepRunReason.New, IncrementalStepRunReason.Modified);
            Assert.AreEqual("KI0001", afterClassEdit.Diagnostics[0].Id);
        }

        static System.Collections.Generic.List<string> HintNames(GeneratorRunResult result)
        {
            var names = new System.Collections.Generic.List<string>();
            foreach (var source in result.GeneratedSources) names.Add(source.HintName);
            return names;
        }

        static void AssertReasons(System.Collections.Immutable.ImmutableArray<IncrementalGeneratorRunStep> steps, params IncrementalStepRunReason[] allowed)
        {
            Assert.IsNotEmpty(steps);
            foreach (var step in steps)
            {
                foreach (var output in step.Outputs)
                    CollectionAssert.Contains(allowed, output.Reason, step.Name + " ran again for a reason the test did not allow");
            }
        }

        static string SourceAt(Diagnostic diagnostic)
        {
            var location = diagnostic.Location;
            return location.SourceTree.GetText().ToString(location.SourceSpan);
        }
    }
}

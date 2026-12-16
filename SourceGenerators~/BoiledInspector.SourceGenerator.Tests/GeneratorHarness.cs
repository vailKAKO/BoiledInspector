using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using BoiledInspector.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using NUnit.Framework;

namespace BoiledInspector.SourceGenerator.Tests
{

    internal static class GeneratorHarness
    {
        public static readonly CSharpParseOptions Parse = new CSharpParseOptions(LanguageVersion.CSharp9);

        const string StandInSource = @"
namespace UnityEngine
{
    public class Object { }
    public class Component : Object { }
    public class Behaviour : Component { }
    public class MonoBehaviour : Behaviour { }
    public class ScriptableObject : Object { }

    public interface ISerializationCallbackReceiver
    {
        void OnBeforeSerialize();
        void OnAfterDeserialize();
    }

    [System.AttributeUsage(System.AttributeTargets.Field)] public sealed class SerializeField : System.Attribute { }
    [System.AttributeUsage(System.AttributeTargets.Field)] public class HideInInspector : System.Attribute { }
    [System.AttributeUsage(System.AttributeTargets.Field)] public sealed class SerializeReference : System.Attribute { }
}

namespace BoiledInspector
{
    [System.AttributeUsage(System.AttributeTargets.Field)] public sealed class KSerializeFieldAttribute : System.Attribute { }

    [System.Serializable]
    public struct KSerializedData
    {
        [UnityEngine.SerializeField] string json;
        public string Json => json ?? string.Empty;
    }

    public interface IKSerializedOwner { }

    public static class KSerialization
    {
        public static void Save(object owner, ref KSerializedData data) { }
        public static void Load(object owner, in KSerializedData data) { }
    }

    public abstract class KSerializedMonoBehaviour : UnityEngine.MonoBehaviour, UnityEngine.ISerializationCallbackReceiver, IKSerializedOwner
    {
        [UnityEngine.SerializeField, UnityEngine.HideInInspector] KSerializedData kSerializedData;
        void UnityEngine.ISerializationCallbackReceiver.OnBeforeSerialize() => KSerialization.Save(this, ref kSerializedData);
        void UnityEngine.ISerializationCallbackReceiver.OnAfterDeserialize() => KSerialization.Load(this, in kSerializedData);
    }

    public abstract class KSerializedScriptableObject : UnityEngine.ScriptableObject, UnityEngine.ISerializationCallbackReceiver, IKSerializedOwner
    {
        [UnityEngine.SerializeField, UnityEngine.HideInInspector] KSerializedData kSerializedData;
        void UnityEngine.ISerializationCallbackReceiver.OnBeforeSerialize() => KSerialization.Save(this, ref kSerializedData);
        void UnityEngine.ISerializationCallbackReceiver.OnAfterDeserialize() => KSerialization.Load(this, in kSerializedData);
    }
}
";

        static readonly ImmutableArray<MetadataReference> Framework = LoadFramework();
        static readonly MetadataReference StandIns = Emit("StandIns", StandInSource, Framework);

        public const string Usings = "using System;\nusing System.Collections.Generic;\nusing UnityEngine;\nusing BoiledInspector;\n";

        public static SyntaxTree File(string source) => CSharpSyntaxTree.ParseText(Usings + source, Parse);

        public static CSharpCompilation Compile(params SyntaxTree[] files)
        {
            return CSharpCompilation.Create("User", files, References(Array.Empty<MetadataReference>()), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        }

        public static Result Run(string source, params MetadataReference[] references)
        {
            var compilation = CSharpCompilation.Create("User", new[] { File(source) }, References(references),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            GeneratorDriver driver = CSharpGeneratorDriver.Create(new[] { new KSerializationGenerator().AsSourceGenerator() }, parseOptions: Parse);
            driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var reported);
            return new Result(driver.GetRunResult(), output, reported);
        }

        public static MetadataReference Library(string name, string source)
        {
            var result = Run(source);
            result.AssertCompiles();
            using var stream = new MemoryStream();
            var emitted = ((CSharpCompilation)result.Output).WithAssemblyName(name).Emit(stream);
            Assert.IsTrue(emitted.Success, string.Join("\n", emitted.Diagnostics));
            return MetadataReference.CreateFromImage(stream.ToArray());
        }

        static IEnumerable<MetadataReference> References(MetadataReference[] extra)
        {
            foreach (var reference in Framework) yield return reference;
            yield return StandIns;
            foreach (var reference in extra) yield return reference;
        }

        static ImmutableArray<MetadataReference> LoadFramework()
        {
            var builder = ImmutableArray.CreateBuilder<MetadataReference>();
            foreach (var path in ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")).Split(Path.PathSeparator))
            {
                var name = Path.GetFileName(path);
                if (name == "netstandard.dll" || name.StartsWith("System.", StringComparison.Ordinal) || name == "mscorlib.dll")
                    builder.Add(MetadataReference.CreateFromFile(path));
            }

            return builder.ToImmutable();
        }

        static MetadataReference Emit(string name, string source, ImmutableArray<MetadataReference> references)
        {
            var compilation = CSharpCompilation.Create(name, new[] { CSharpSyntaxTree.ParseText(source, Parse) }, references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            using var stream = new MemoryStream();
            var emitted = compilation.Emit(stream);
            if (!emitted.Success) throw new InvalidOperationException(string.Join("\n", emitted.Diagnostics));
            return MetadataReference.CreateFromImage(stream.ToArray());
        }

        public sealed class Result
        {
            public readonly GeneratorDriverRunResult Run;
            public readonly Compilation Output;
            readonly ImmutableArray<Diagnostic> reported;

            public Result(GeneratorDriverRunResult run, Compilation output, ImmutableArray<Diagnostic> reported)
            {
                Run = run;
                Output = output;
                this.reported = reported;
            }

            public int SourceCount => Run.Results[0].GeneratedSources.Length;

            public string SourceOf(string name)
            {
                foreach (var generated in Run.Results[0].GeneratedSources)
                    if (generated.HintName.StartsWith(name + ".", StringComparison.Ordinal)) return generated.SourceText.ToString();
                Assert.Fail("No source was generated for " + name + ". Generated: " + string.Join(", ", HintNames()));
                return null;
            }

            public List<string> HintNames()
            {
                var names = new List<string>();
                foreach (var generated in Run.Results[0].GeneratedSources) names.Add(generated.HintName);
                return names;
            }

            public void AssertCompiles()
            {
                Assert.IsEmpty(reported, "The generator reported: " + string.Join("\n", reported));
                var problems = new List<string>();
                foreach (var diagnostic in Output.GetDiagnostics())
                {
                    var tree = diagnostic.Location.SourceTree;
                    var inGenerated = tree != null && tree.FilePath.EndsWith(".KSerialization.g.cs", StringComparison.Ordinal);
                    if (diagnostic.Severity == DiagnosticSeverity.Error || diagnostic.Severity == DiagnosticSeverity.Warning && inGenerated) problems.Add(diagnostic.ToString());
                }

                Assert.IsEmpty(problems, string.Join("\n", problems) + "\n\n" + string.Join("\n----\n", Sources()));
            }

            IEnumerable<string> Sources()
            {
                foreach (var generated in Run.Results[0].GeneratedSources) yield return generated.HintName + "\n" + generated.SourceText;
            }

            public List<Diagnostic> Analyze()
            {
                var errors = new List<string>();
                foreach (var diagnostic in Output.GetDiagnostics())
                    if (diagnostic.Severity == DiagnosticSeverity.Error) errors.Add(diagnostic.ToString());
                Assert.IsEmpty(errors, "The source does not compile");
                var analyzers = ImmutableArray.Create<DiagnosticAnalyzer>(new NotSavedInPlaceAnalyzer());
                return new List<Diagnostic>(Output.WithAnalyzers(analyzers).GetAnalyzerDiagnosticsAsync().Result);
            }

            public Diagnostic Single()
            {
                Assert.AreEqual(1, reported.Length, "The generator reported: " + string.Join("\n", reported));
                return reported[0];
            }

            public INamedTypeSymbol Type(string metadataName)
            {
                var type = Output.GetTypeByMetadataName(metadataName);
                Assert.IsNotNull(type, metadataName + " is not in the compilation");
                return type;
            }

            public bool SavesItself(string metadataName)
            {
                var type = Type(metadataName);
                var receives = false;
                foreach (var implemented in type.Interfaces)
                    if (implemented.ToDisplayString() == "UnityEngine.ISerializationCallbackReceiver") receives = true;
                foreach (var member in type.GetMembers("kSerializedData"))
                    if (member is IFieldSymbol field && field.Type.ToDisplayString() == "BoiledInspector.KSerializedData") return receives;
                return false;
            }
        }
    }
}

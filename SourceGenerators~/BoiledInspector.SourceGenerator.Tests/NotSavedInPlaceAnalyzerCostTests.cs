using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Text;
using BoiledInspector.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using NUnit.Framework;

namespace BoiledInspector.SourceGenerator.Tests
{

    public sealed class NotSavedInPlaceAnalyzerCostTests
    {

        [DiagnosticAnalyzer(LanguageNames.CSharp)]
        sealed class EmptyAnalyzer : DiagnosticAnalyzer
        {
            public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => new NotSavedInPlaceAnalyzer().SupportedDiagnostics;

            public override void Initialize(AnalysisContext context)
            {
                context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
                context.EnableConcurrentExecution();
                context.RegisterCompilationStartAction(static start =>
                {
                    start.RegisterSymbolAction(static _ => { }, SymbolKind.NamedType);
                    start.RegisterCompilationEndAction(static _ => { });
                });
            }
        }

        const int DataTypes = 2000;
        const int Behaviours = 1000;
        const int Lost = 5;

        static string LargeProject()
        {
            var source = new StringBuilder();
            for (var i = 0; i < DataTypes; i++)
            {
                source.Append("[Serializable] public partial class Data").Append(i).Append(" {\n")
                    .Append("  public int a; public string b; [SerializeField] float c; public Vector3 d;\n")
                    .Append("  public Data").Append((i + 1) % DataTypes).Append(" next;\n")
                    .Append("  public List<Data").Append((i + 7) % DataTypes).Append("> list;\n")
                    .Append("  [SerializeField] Data").Append((i + 13) % DataTypes).Append("[] array;\n")
                    .Append("  [NonSerialized] public Data").Append((i + 17) % DataTypes).Append(" skipped;\n");
                if (i % 4 == 0) source.Append("  [KSerializeField, NonSerialized] public Dictionary<string, int> map;\n");
                source.Append("  public int Sum() { var s = a; for (var k = 0; k < 3; k++) s += k * a; return s + (b ?? string.Empty).Length; }\n}\n");
            }

            for (var i = 0; i < Lost; i++) source.Append("[Serializable] public class Lost").Append(i).Append(" { [KSerializeField, NonSerialized] public HashSet<int> marks; }\n");

            for (var i = 0; i < Behaviours; i++)
            {
                source.Append("public class Behaviour").Append(i).Append(" : MonoBehaviour {\n")
                    .Append("  public Data").Append(i % DataTypes).Append(" first;\n")
                    .Append("  public List<Data").Append(i * 3 % DataTypes).Append("> many;\n")
                    .Append("  [SerializeField] Data").Append(i * 5 % DataTypes).Append("[] array;\n")
                    .Append("  public int x; public string y; [SerializeField] float z; public Vector3 w; public bool v; public long u; public double t;\n");
                if (i < Lost) source.Append("  public Lost").Append(i).Append(" lost;\n");
                source.Append("  void Update() { x += (int)z; if (first != null) x += first.Sum(); }\n}\n");
            }

            return "public struct Vector3 { public float x, y, z; }\n" + source;
        }

        [Test]
        public void TheWalkCostsLittleNextToCompilingALargeProject()
        {
            var source = LargeProject();
            var analyzer = new NotSavedInPlaceAnalyzer();
            var options = new CompilationWithAnalyzersOptions(new AnalyzerOptions(ImmutableArray<AdditionalText>.Empty), null, true, false);
            var alone = new List<double>();
            var together = new List<double>();
            var withEmpty = new List<double>();
            var reports = 0;

            for (var run = 0; run < 4; run++)
            {
                var compilerOnly = GeneratorHarness.Run(source).Output;
                var watch = Stopwatch.StartNew();
                var errors = 0;
                foreach (var diagnostic in compilerOnly.GetDiagnostics())
                    if (diagnostic.Severity == DiagnosticSeverity.Error) errors++;
                var aloneTime = watch.Elapsed.TotalMilliseconds;
                Assert.AreEqual(0, errors);

                var withAnalyzer = GeneratorHarness.Run(source).Output.WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(analyzer), options);
                watch.Restart();
                var all = withAnalyzer.GetAllDiagnosticsAsync().Result;
                var togetherTime = watch.Elapsed.TotalMilliseconds;
                reports = 0;
                foreach (var diagnostic in all)
                    if (diagnostic.Id == "KI0005") reports++;

                var withNothing = GeneratorHarness.Run(source).Output.WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new EmptyAnalyzer()), options);
                watch.Restart();
                withNothing.GetAllDiagnosticsAsync().Wait();
                var emptyTime = watch.Elapsed.TotalMilliseconds;

                if (run == 0) continue;
                alone.Add(aloneTime);
                together.Add(togetherTime);
                withEmpty.Add(emptyTime);
            }

            alone.Sort();
            together.Sort();
            withEmpty.Sort();
            TestContext.Progress.WriteLine($"{DataTypes + Behaviours + Lost + 1} types, median of {alone.Count}: compiler alone {alone[1]:0} ms [{string.Join(", ", Format(alone))}], " +
                                           $"with an analyzer that does nothing {withEmpty[1]:0} ms [{string.Join(", ", Format(withEmpty))}], " +
                                           $"with KI0005's analyzer {together[1]:0} ms [{string.Join(", ", Format(together))}]");
            Assert.AreEqual(Lost, reports, "One error for each field that holds a class nothing saves, none for the rest");

            Assert.Less(together[1] - withEmpty[1], alone[1], "The walk costs less than compiling the whole project once more");
        }

        static List<string> Format(List<double> values)
        {
            var texts = new List<string>();
            foreach (var value in values) texts.Add(value.ToString("0.0"));
            return texts;
        }
    }
}

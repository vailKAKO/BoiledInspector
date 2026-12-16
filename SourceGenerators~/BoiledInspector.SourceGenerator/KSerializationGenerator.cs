using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace BoiledInspector.SourceGenerator
{

    [Generator(LanguageNames.CSharp)]
    public sealed class KSerializationGenerator : IIncrementalGenerator
    {

        public const string PlansStep = "KSerializationPlans";

        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            var plans = context.SyntaxProvider.ForAttributeWithMetadataName(
                    KnownTypes.FieldAttributeName,
                    static (node, _) => node is VariableDeclaratorSyntax,
                    static (attributeContext, token) =>
                        OwnerPlan.For(attributeContext.TargetSymbol.ContainingType, new KnownTypes(attributeContext.SemanticModel.Compilation), token))
                .WithTrackingName(PlansStep)
                .Where(static plan => plan != null)
                .Collect();
            context.RegisterSourceOutput(plans, static (production, all) => Emit(production, all));
        }

        static void Emit(SourceProductionContext production, ImmutableArray<OwnerPlan> plans)
        {
            var done = new HashSet<string>();
            var hintNames = new HashSet<string>();
            foreach (var plan in plans)
            {
                if (!done.Add(plan.Key)) continue;
                if (plan.Descriptor != null) production.ReportDiagnostic(Diagnostic.Create(plan.Descriptor, plan.Location, plan.Arguments));
                if (plan.Source == null) continue;

                var hintName = plan.HintName;

                for (var i = 2; !hintNames.Add(hintName); i++) hintName = plan.HintName.Replace(".KSerialization.g.cs", "." + i + ".KSerialization.g.cs");
                production.AddSource(hintName, plan.Source);
            }
        }
    }
}

#if ROSLYN38
namespace Immutype
{
    using Core;

    [Generator]
    public class SourceGenerator : ISourceGenerator
    {
        private static readonly Composition Composition = new();

        public void Initialize(GeneratorInitializationContext context) { }

        public void Execute(GeneratorExecutionContext context)
        {
            /*if (!Debugger.IsAttached)
            {
                Debugger.Launch();
            }*/

            var root = Composition.Root;
            if (context.AnalyzerConfigOptions.GlobalOptions.TryGetValue("build_property.ImmutypeAPI", out var valueStr) && bool.TryParse(valueStr, out var value) && value == false)
            {
                return;
            }

            foreach (var source in root.ComponentsBuilder.Build(context.CancellationToken))
            {
                context.AddSource(source.HintName, source.Code);
            }

            // The incremental pipeline is not available here, so the culture is resolved through the
            // same options, and every message of this run is localized with it.
            var options = new GeneratorOptionsInfo(true, CultureOptions.GetCulture(context.AnalyzerConfigOptions.GlobalOptions));
            var specs = new List<TypeSpec>();
            foreach (var tree in context.Compilation.SyntaxTrees)
            {
                var rootNode = tree.GetRoot(context.CancellationToken);
                var semanticModel = context.Compilation.GetSemanticModel(tree);
                foreach (var typeDeclarationSyntax in rootNode.DescendantNodes().OfType<TypeDeclarationSyntax>())
                {
                    if (!root.SyntaxFilter.IsAccepted(typeDeclarationSyntax))
                    {
                        continue;
                    }

                    var result = TypeSpecFactory.CheckAccepted(typeDeclarationSyntax, root.SyntaxInfo)
                                 ?? root.TypeSpecFactory.Create(typeDeclarationSyntax, semanticModel.Compilation);

                    foreach (var diagnostic in result.Diagnostics)
                    {
                        context.ReportDiagnostic(diagnostic.ToDiagnostic(options.Culture));
                    }

                    if (result.Spec is { } spec)
                    {
                        specs.Add(spec);
                    }
                }
            }

            foreach (var source in root.SourceBuilder.Build(specs))
            {
                context.AddSource(source.HintName, source.Code);
            }
        }
    }
}
#endif

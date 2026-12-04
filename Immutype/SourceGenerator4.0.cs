#if !ROSLYN38
namespace Immutype
{
    using Core;

    [Generator(LanguageNames.CSharp)]
    public class SourceGenerator : IIncrementalGenerator
    {
        private static readonly Composition Composition = new();

        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            /*if (!Debugger.IsAttached)
            {
                Debugger.Launch();
            }*/

            var root = Composition.Root;
            var isApiEnabled = context.AnalyzerConfigOptionsProvider.Select((options, _) =>
                !options.GlobalOptions.TryGetValue("build_property.ImmutypeAPI", out var valueStr)
                || !bool.TryParse(valueStr, out var value)
                || value);

            context.RegisterSourceOutput(isApiEnabled, (ctx, enabled) =>
            {
                if (!enabled)
                {
                    return;
                }

                foreach (var source in root.ComponentsBuilder.Build(ctx.CancellationToken))
                {
                    ctx.AddSource(source.HintName, source.Code);
                }
            });

            // The transform produces the equatable model of a target type, so the generator
            // reruns only for the types that changed instead of the whole compilation.
            var results = context.SyntaxProvider.CreateSyntaxProvider(
                    (node, _) => node is TypeDeclarationSyntax typeDeclarationSyntax && root.SyntaxFilter.IsAccepted(typeDeclarationSyntax),
                    (syntaxContext, _) => Transform((TypeDeclarationSyntax)syntaxContext.Node, syntaxContext.SemanticModel.Compilation))
                .Where(result => result is not null)
                .Select((result, _) => result!);

            var sources = results.Combine(isApiEnabled).Select((pair, _) => (pair.Left, pair.Right));
            context.RegisterSourceOutput(sources, (ctx, pair) =>
            {
                if (!pair.Right)
                {
                    return;
                }

                foreach (var diagnostic in pair.Left.Diagnostics)
                {
                    ctx.ReportDiagnostic(diagnostic.ToDiagnostic());
                }

                if (pair.Left.Spec is { } spec)
                {
                    foreach (var source in root.SourceBuilder.Build([spec]))
                    {
                        ctx.AddSource(source.HintName, source.Code);
                    }
                }
            });
        }

        private static TypeSpecResult? Transform(TypeDeclarationSyntax syntax, Compilation compilation)
        {
            var root = Composition.Root;
            return TypeSpecFactory.CheckAccepted(syntax, root.SyntaxInfo)
                   ?? root.TypeSpecFactory.Create(syntax, compilation);
        }
    }
}
#endif

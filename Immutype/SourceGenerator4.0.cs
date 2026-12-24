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
            var options = context.AnalyzerConfigOptionsProvider.Select(GetOptions);

            context.RegisterSourceOutput(options, (ctx, value) =>
            {
                // The contracts are the API of Immutype itself, so an assembly that takes them from
                // another package suppresses their generation with the ImmutypeAPI property and
                // still gets the methods for its own target types.
                if (!value.IsApiEnabled)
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
                (syntaxContext, _) => Transform((TypeDeclarationSyntax)syntaxContext.Node, syntaxContext.SemanticModel.Compilation));

            var sources = results.Combine(options).Select((pair, _) => (pair.Left, pair.Right));
            context.RegisterSourceOutput(sources, (ctx, pair) =>
            {
                var culture = pair.Right.Culture;
                foreach (var diagnostic in pair.Left.Diagnostics)
                {
                    ctx.ReportDiagnostic(diagnostic.ToDiagnostic(culture));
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

        private static GeneratorOptionsInfo GetOptions(AnalyzerConfigOptionsProvider options, CancellationToken cancellationToken) =>
            new(
                !options.GlobalOptions.TryGetValue("build_property.ImmutypeAPI", out var valueStr)
                || !bool.TryParse(valueStr, out var value)
                || value,
                CultureOptions.GetCulture(options.GlobalOptions));

        private static TypeSpecResult Transform(TypeDeclarationSyntax syntax, Compilation compilation)
        {
            var root = Composition.Root;
            return TypeSpecFactory.CheckAccepted(syntax, root.SyntaxInfo, compilation)
                   ?? root.TypeSpecFactory.Create(syntax, compilation);
        }
    }
}
#endif

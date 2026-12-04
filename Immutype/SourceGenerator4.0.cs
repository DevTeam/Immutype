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
            var types = context.SyntaxProvider.CreateSyntaxProvider(
                    (node, _) => node is TypeDeclarationSyntax typeDeclarationSyntax && root.SyntaxFilter.IsAccepted(typeDeclarationSyntax),
                    (syntaxContext, _) => root.TypeSpecFactory.Create((TypeDeclarationSyntax)syntaxContext.Node, syntaxContext.SemanticModel.Compilation))
                .Where(spec => spec is not null)
                .Select((spec, _) => spec!);

            var sources = types.Combine(isApiEnabled).Select((pair, _) => (pair.Left, pair.Right));
            context.RegisterSourceOutput(sources, (ctx, pair) =>
            {
                if (!pair.Right)
                {
                    return;
                }

                foreach (var source in root.SourceBuilder.Build([pair.Left]))
                {
                    ctx.AddSource(source.HintName, source.Code);
                }
            });
        }
    }
}
#endif

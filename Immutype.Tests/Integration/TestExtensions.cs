// ReSharper disable StringLiteralTypo
namespace Immutype.Tests.Integration;

using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

public static class TestExtensions
{
    // The references and their metadata are loaded once and shared by every test, so a test does
    // not reopen the same assemblies on each run.
    private static readonly Lazy<MetadataReference[]> References = new(CreateReferences);

    // The console output is redirected for the run, so only one program runs at a time.
    private static readonly object ExecutionLock = new();

    private static MetadataReference[] CreateReferences() => [
        MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
        MetadataReference.CreateFromFile(GetSystemAssemblyPathByName("netstandard.dll")),
        MetadataReference.CreateFromFile(GetSystemAssemblyPathByName("System.Runtime.dll")),
        MetadataReference.CreateFromFile(typeof(Enumerable).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(List<object>).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(System.Collections.Concurrent.ConcurrentDictionary<object, object>).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(ImmutableList<object>).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(SortedSet<object>).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(Console).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(IServiceProvider).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(HttpClient).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(Uri).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(SourceGenerator).Assembly.Location)
    ];

    private static CSharpCompilation CreateCompilation() =>
        CSharpCompilation
            .Create("Sample")
            .AddReferences(References.Value);

    public static IReadOnlyList<string> Run(this string setupCode, out string generatedCode, RunOptions? options = null)
    {
        var curOptions = options ?? new RunOptions();
        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(curOptions.LanguageVersion);

        var hostCode = """
                       
                                   using System;
                                   using System.Collections.Generic;
                                   using System.Collections.Immutable;
                                   using System.Linq;
                                   using Immutype;
                                   using Sample;
                       
                                   namespace Sample { public class Program { public static void Main() {
                       """ + curOptions.Statements + "} } }";

        var additionalCode = curOptions.AdditionalCode.Select(code => CSharpSyntaxTree.ParseText(code, parseOptions)).ToArray();

        var compilation = CreateCompilation()
            .WithOptions(
                new CSharpCompilationOptions(OutputKind.ConsoleApplication)
                    .WithNullableContextOptions(options?.NullableContextOptions ?? NullableContextOptions.Disable))
            .AddSyntaxTrees(CSharpSyntaxTree.ParseText(setupCode, parseOptions))
            .AddSyntaxTrees(additionalCode);

        var generator = new SourceGenerator();
        var optionsProvider = curOptions.ImmutypeApi == null
            ? null
            : new TestAnalyzerConfigOptionsProvider(new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "build_property.ImmutypeAPI", curOptions.ImmutypeApi },
                { "build_property.ImmutypeCulture", "en" }
            });
        var driver = CSharpGeneratorDriver.Create(
#if ROSLYN38
            [generator],
#else
            [generator.AsSourceGenerator()],
#endif
            parseOptions: parseOptions,
            optionsProvider: optionsProvider)
            .RunGeneratorsAndUpdateCompilation(compilation, out var updatedCompilation, out var diagnostics);

        generatedCode = string.Join(Environment.NewLine, driver.GetRunResult().Results
            .SelectMany(result => result.GeneratedSources)
            .Select(source => source.HintName + Environment.NewLine + Environment.NewLine + source.SourceText));
        Assert.DoesNotContain(diagnostics, diagnostic => diagnostic.Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning);
        var compilationWithHost = ((CSharpCompilation)updatedCompilation)
            .AddSyntaxTrees(CSharpSyntaxTree.ParseText(hostCode, parseOptions));

        // Emit reports the same errors and warnings as GetDiagnostics, so the compilation is
        // checked once by its own result.
        using var assemblyStream = new MemoryStream();
        var emitResult = compilationWithHost.Emit(assemblyStream);
        var errors = (
                from diagnostic in emitResult.Diagnostics
                where diagnostic.Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning
                select GetErrorMessage(diagnostic))
            .ToList();
        Assert.False(!emitResult.Success || errors.Count != 0,
            string.Join(Environment.NewLine + Environment.NewLine, errors) + Environment.NewLine + Environment.NewLine + generatedCode);

        assemblyStream.Position = 0;
        return Execute(assemblyStream);
    }

    // The compiled program runs in the test process inside a collectible load context, with the
    // console output redirected for the duration of the run. No external process, runtime config or
    // temporary file is needed, so the run does not depend on the installed dotnet and leaves no
    // files behind when the program or the test fails.
    private static IReadOnlyList<string> Execute(Stream assemblyStream)
    {
        lock (ExecutionLock)
        {
            var originalOut = Console.Out;
            var writer = new StringWriter();
            try
            {
                Console.SetOut(writer);
                var loadContext = new AssemblyLoadContext("Immutype.Tests", isCollectible: true);
                try
                {
                    var assembly = loadContext.LoadFromStream(assemblyStream);
                    var main = assembly.GetType("Sample.Program")?.GetMethod("Main", BindingFlags.Public | BindingFlags.Static)
                               ?? throw new InvalidOperationException("The compiled program has no entry point.");
                    try
                    {
                        main.Invoke(null, null);
                    }
                    catch (TargetInvocationException exception) when (exception.InnerException != null)
                    {
                        throw new InvalidOperationException(
                            $"The compiled program failed: {exception.InnerException}{Environment.NewLine}{writer}",
                            exception.InnerException);
                    }
                }
                finally
                {
                    loadContext.Unload();
                }
            }
            finally
            {
                Console.SetOut(originalOut);
            }

            var lines = writer.ToString()
                .Split('\n')
                .Select(line => line.TrimEnd('\r'))
                .ToList();
            if (lines.Count > 0 && lines[^1].Length == 0)
            {
                lines.RemoveAt(lines.Count - 1);
            }

            return lines;
        }
    }

    private static string GetErrorMessage(Diagnostic diagnostic)
    {
        var description = diagnostic.GetMessage();
        if (!diagnostic.Location.IsInSource)
        {
            return description;
        }

        var source = diagnostic.Location.SourceTree.ToString();
        var span = source.Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length);
        return description
               + Environment.NewLine + Environment.NewLine
               + diagnostic
               + Environment.NewLine + Environment.NewLine
               + span
               + Environment.NewLine + Environment.NewLine
               + "Line " + (diagnostic.Location.GetMappedLineSpan().StartLinePosition.Line + 1)
               + Environment.NewLine
               + Environment.NewLine
               + string.Join(
                   Environment.NewLine,
                   source.Split(Environment.NewLine)
                       .Select(
                           (line, number) => $"/*{number + 1:0000}*/ {line}")
               );
    }

    private static string GetSystemAssemblyPathByName(string assemblyName) =>
        Path.Combine(Path.GetDirectoryName(typeof(object).Assembly.Location) ?? string.Empty, assemblyName);

    // The generator reads its build properties from the analyzer config options, so a test passes
    // them the same way the compiler does.
    private sealed class TestAnalyzerConfigOptionsProvider(IDictionary<string, string> values) : AnalyzerConfigOptionsProvider
    {
        private readonly AnalyzerConfigOptions _options = new TestAnalyzerConfigOptions(values);

        public override AnalyzerConfigOptions GlobalOptions => _options;

        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => _options;

        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => _options;

        private sealed class TestAnalyzerConfigOptions(IDictionary<string, string> values) : AnalyzerConfigOptions
        {
#pragma warning disable CS8765
            public override bool TryGetValue(string key, out string? value) => values.TryGetValue(key, out value);
#pragma warning restore CS8765
        }
    }
}

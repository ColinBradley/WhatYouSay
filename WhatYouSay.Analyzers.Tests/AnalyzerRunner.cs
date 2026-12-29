using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace WhatYouSay.Analyzers.Tests;

/// <summary>Runs an analyzer over source code given as text.</summary>
internal static class AnalyzerRunner
{
    private static readonly IReadOnlyList<MetadataReference> sFrameworkReferences =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(p => Path.GetFileName(p).StartsWith("System.", StringComparison.Ordinal))
            .Select(p => MetadataReference.CreateFromFile(p)),
    ];

    /// <summary>
    /// Returns the source text that each diagnostic points at, in source order.
    /// Throws if the source doesn't compile.
    /// </summary>
    public static async Task<IReadOnlyList<string>> FlaggedAsync(
        DiagnosticAnalyzer analyzer,
        string source,
        CancellationToken cancellationToken,
        params IEnumerable<MetadataReference> references)
    {
        var compilation = Compile(assemblyName: "Caller", source: source, references);
        var diagnostics = await compilation.WithAnalyzers([analyzer]).GetAnalyzerDiagnosticsAsync(cancellationToken);

        return
        [
            .. diagnostics
                .OrderBy(d => d.Location.SourceSpan.Start)
                .Select(d => d.Location.SourceTree!.GetText(cancellationToken).ToString(d.Location.SourceSpan)),
        ];
    }

    /// <summary>Compiles a library, for the source under test to reference.</summary>
    public static MetadataReference Library(string assemblyName, string source)
    {
        using var image = new MemoryStream();

        Compile(assemblyName: assemblyName, source: source, []).Emit(image);

        return MetadataReference.CreateFromImage(image.ToArray());
    }

    private static CSharpCompilation Compile(
        string assemblyName,
        string source,
        IEnumerable<MetadataReference> references)
    {
        var compilation = CSharpCompilation.Create(
            assemblyName,
            [CSharpSyntaxTree.ParseText(source)],
            [.. sFrameworkReferences, .. references],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var errors = compilation.GetDiagnostics().Where(d => d.Severity is DiagnosticSeverity.Error).ToList();

        return errors.Count == 0
            ? compilation
            : throw new ArgumentException(string.Join(Environment.NewLine, errors), nameof(source));
    }
}

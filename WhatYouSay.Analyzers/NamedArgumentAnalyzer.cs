using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace WhatYouSay.Analyzers;

/// <summary>
/// Reports each unnamed argument that shares its parameter type with another argument of the same call.
/// The compiler can't tell when two such arguments are the wrong way round.
/// Only calls to this repository's own code are checked,
/// because names add little to well-known calls such as <c>Math.Max</c> and <c>Assert.AreEqual</c>.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NamedArgumentAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "WYS0002";

    private const string OwnAssemblyPrefix = "WhatYouSay";

    private static readonly DiagnosticDescriptor sRule = new(
        id: DiagnosticId,
        title: "Name arguments that share a type",
        messageFormat: "Name the argument '{0}', because this call passes several of type '{1}'",
        category: "Style",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [sRule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterOperationAction(
            context =>
            {
                var call = (IInvocationOperation)context.Operation;
                Analyze(context, call.TargetMethod, call.Arguments);
            },
            OperationKind.Invocation);
        context.RegisterOperationAction(
            context =>
            {
                var creation = (IObjectCreationOperation)context.Operation;
                Analyze(context, creation.Constructor, creation.Arguments);
            },
            OperationKind.ObjectCreation);
    }

    private static void Analyze(
        OperationAnalysisContext context,
        IMethodSymbol? method,
        ImmutableArray<IArgumentOperation> arguments)
    {
        if (arguments.Length < 2 || method is null || !IsOwnCode(method.ContainingAssembly, context.Compilation))
        {
            return;
        }

        // Leave out what the caller didn't write as an argument of its own:
        // defaults, the values of a params list, and the receiver of an extension method.
        var groups = arguments
            .Where(a => a is { ArgumentKind: ArgumentKind.Explicit, Parameter: not null, Syntax: ArgumentSyntax })
            .GroupBy(a => a.Parameter!.Type, SymbolEqualityComparer.Default)
            .Where(g => g.Count() > 1);

        foreach (var group in groups)
        {
            var typeName = group.Key!.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);

            foreach (var argument in group)
            {
                if (argument.Syntax is ArgumentSyntax { NameColon: null } syntax)
                {
                    context.ReportDiagnostic(
                        Diagnostic.Create(sRule, syntax.GetLocation(), argument.Parameter!.Name, typeName));
                }
            }
        }
    }

    private static bool IsOwnCode(IAssemblySymbol? assembly, Compilation compilation)
    {
        return assembly is not null
            && (SymbolEqualityComparer.Default.Equals(assembly, compilation.Assembly)
                || assembly.Name.StartsWith(OwnAssemblyPrefix, StringComparison.Ordinal));
    }
}

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace WhatYouSay.Analyzers;

/// <summary>
/// Reports a string that escapes a quote where a raw string would not need to.
/// A string that also holds a line break or another escape, such as <c>\n</c>, is allowed.
/// A raw string can only hold those as the characters themselves,
/// and its line breaks would follow the line endings of the source file.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class EscapedQuoteAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "WYS0001";

    private static readonly DiagnosticDescriptor sRule = new(
        id: DiagnosticId,
        title: "Use a raw string for text that contains quotes",
        messageFormat: "Use a raw string instead of escaping the quotes",
        category: "Style",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [sRule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterSyntaxNodeAction(
            AnalyzeLiteral,
            SyntaxKind.StringLiteralExpression,
            SyntaxKind.Utf8StringLiteralExpression);
        context.RegisterSyntaxNodeAction(AnalyzeInterpolated, SyntaxKind.InterpolatedStringExpression);
    }

    private static void AnalyzeLiteral(SyntaxNodeAnalysisContext context)
    {
        var token = ((LiteralExpressionSyntax)context.Node).Token;

        // While someone is typing a string, its closing quote can be missing.
        if (token.ContainsDiagnostics)
        {
            return;
        }

        if (!token.IsKind(SyntaxKind.StringLiteralToken) && !token.IsKind(SyntaxKind.Utf8StringLiteralToken))
        {
            return;
        }

        var start = token.Text.IndexOf('"') + 1;
        var content = token.Text.Substring(start, token.Text.LastIndexOf('"') - start);

        Report(context, content, isVerbatim: token.Text[0] is '@');
    }

    private static void AnalyzeInterpolated(SyntaxNodeAnalysisContext context)
    {
        var node = (InterpolatedStringExpressionSyntax)context.Node;

        if (node.ContainsDiagnostics)
        {
            return;
        }

        var isVerbatim = node.StringStartToken.IsKind(SyntaxKind.InterpolatedVerbatimStringStartToken);

        if (!isVerbatim && !node.StringStartToken.IsKind(SyntaxKind.InterpolatedStringStartToken))
        {
            return;
        }

        var content = string.Concat(node.Contents.OfType<InterpolatedStringTextSyntax>().Select(t => t.TextToken.Text));

        Report(context, content, isVerbatim);
    }

    private static void Report(SyntaxNodeAnalysisContext context, string content, bool isVerbatim)
    {
        var needsRawString = isVerbatim
            ? content.Contains("\"\"") && content.IndexOfAny(['\r', '\n']) < 0
            : EscapesOnlyQuotes(content);

        if (needsRawString)
        {
            context.ReportDiagnostic(Diagnostic.Create(sRule, context.Node.GetLocation()));
        }
    }

    /// <summary>
    /// Whether the text of a regular string escapes a quote, and nothing that a raw string can't show as it is.
    /// </summary>
    private static bool EscapesOnlyQuotes(string content)
    {
        var hasQuote = false;

        for (var index = content.IndexOf('\\'); index >= 0; index = content.IndexOf('\\', index + 2))
        {
            switch (content[index + 1])
            {
                case '"':
                    hasQuote = true;
                    break;
                case '\\' or '\'':
                    break;
                default:
                    return false;
            }
        }

        return hasQuote;
    }
}

namespace WhatYouSay.Analyzers.Tests;

[TestClass]
public class EscapedQuoteAnalyzerTests
{
    public required TestContext TestContext { get; init; }

    [TestMethod]
    [DataRow("""
        "say \"hi\" now"
        """, DisplayName = "regular")]
    [DataRow("""
        $"say \"{1}\" now"
        """, DisplayName = "interpolated")]
    [DataRow("""
        @"say ""hi"" now"
        """, DisplayName = "verbatim")]
    [DataRow("""
        $@"say ""{1}"" now"
        """, DisplayName = "interpolated verbatim")]
    [DataRow("""
        "C:\\temp \"hi\""
        """, DisplayName = "with a backslash")]
    public async Task Flags_a_string_that_escapes_a_quote(string expression)
    {
        Assert.AreSequenceEqual([expression], await this.FlaggedAsync($"object Value = {expression};"));
    }

    [TestMethod]
    [DataRow("""
        "say \"hi\"\n"
        """, DisplayName = "another escape")]
    [DataRow("""
        $"say \"{1}\"\t"
        """, DisplayName = "another escape, interpolated")]
    [DataRow(""""
        @"say
        ""hi"""
        """", DisplayName = "verbatim over several lines")]
    [DataRow("""
        "C:\\temp"
        """, DisplayName = "backslash without a quote")]
    [DataRow("""
        '"'
        """, DisplayName = "character")]
    [DataRow(""""
        """say "hi" now"""
        """", DisplayName = "raw")]
    [DataRow(""""
        $"""say "{1}" now"""
        """", DisplayName = "interpolated raw")]
    public async Task Allows_a_string_with_nothing_to_gain(string expression)
    {
        Assert.IsEmpty(await this.FlaggedAsync($"object Value = {expression};"));
    }

    [TestMethod]
    public async Task Flags_a_utf8_string()
    {
        var flagged = await this.FlaggedAsync("""
            static System.ReadOnlySpan<byte> Value => "say \"hi\" now"u8;
            """);

        Assert.HasCount(1, flagged);
    }

    [TestMethod]
    [DataRow("""
        "say hi;
        """, DisplayName = "no closing quote")]
    [DataRow("""
        "say \"hi\";
        """, DisplayName = "only escaped quotes")]
    [DataRow("""
        $"say \"{1}\";
        """, DisplayName = "interpolated")]
    [DataRow("""
        @"say ""hi;
        """, DisplayName = "verbatim")]
    public async Task Ignores_a_string_that_is_still_being_typed(string rest)
    {
        var flagged = await AnalyzerRunner.FlaggedInUnfinishedAsync(
            new EscapedQuoteAnalyzer(),
            $$"""class Subject { object Value = {{rest}}""",
            this.TestContext.CancellationToken);

        Assert.IsEmpty(flagged);
    }

    private Task<IReadOnlyList<string>> FlaggedAsync(string member)
    {
        return AnalyzerRunner.FlaggedAsync(
            new EscapedQuoteAnalyzer(),
            $$"""class Subject { {{member}} }""",
            this.TestContext.CancellationToken);
    }
}

namespace WhatYouSay.Analyzers.Tests;

[TestClass]
public class NamedArgumentAnalyzerTests
{
    private const string Library = """
        public class Topic
        {
            public Topic() { }
            public Topic(string code, string title) { }
            public static void Save(int id, bool isOpen, bool isListed) { }
            public static void Find(string code, int limit = 1, string title = "") { }
            public static void Log(string format, params string[] values) { }
            public static void Swap<T>(T first, T second) { }
        }

        public static class Extensions
        {
            public static void Tag(this string text, string name) { }
        }
        """;

    public required TestContext TestContext { get; init; }

    [TestMethod]
    [DataRow("Topic.Save(1, true, false)", "true|false", DisplayName = "only the arguments that share a type")]
    [DataRow("Topic.Save(1, isOpen: true, false)", "false", DisplayName = "one already named")]
    [DataRow("""Topic.Find("a", 1, "b")""", """
        "a"|"b"
        """, DisplayName = "not next to each other")]
    [DataRow("Topic.Swap(1, 2)", "1|2", DisplayName = "generic")]
    [DataRow("""new Topic("a", "b")""", """
        "a"|"b"
        """, DisplayName = "constructor")]
    public async Task Flags_unnamed_arguments_that_share_a_type(string call, string expected)
    {
        Assert.AreSequenceEqual(expected.Split('|'), await this.FlaggedAsync(call, library: "WhatYouSay"));
    }

    [TestMethod]
    [DataRow("Topic.Save(1, isOpen: true, isListed: false)", DisplayName = "named")]
    [DataRow("""Topic.Find("a", 2)""", DisplayName = "default left out")]
    [DataRow("""Topic.Log("a", "b", "c")""", DisplayName = "params values")]
    [DataRow("""
        "a".Tag("b")
        """, DisplayName = "extension receiver")]
    [DataRow("System.Math.Max(1, 2)", DisplayName = "framework")]
    public async Task Allows_every_other_call(string call)
    {
        Assert.IsEmpty(await this.FlaggedAsync(call, library: "WhatYouSay"));
    }

    [TestMethod]
    public async Task Allows_a_call_to_another_library()
    {
        Assert.IsEmpty(await this.FlaggedAsync("Topic.Save(1, true, false)", library: "Other"));
    }

    [TestMethod]
    public async Task Flags_a_call_within_the_same_assembly()
    {
        var flagged = await AnalyzerRunner.FlaggedAsync(
            new NamedArgumentAnalyzer(),
            """
            class Base(int low, int high);
            class Derived() : Base(1, 2);
            """,
            this.TestContext.CancellationToken);

        Assert.AreSequenceEqual(["1", "2"], flagged);
    }

    private Task<IReadOnlyList<string>> FlaggedAsync(string call, string library)
    {
        return AnalyzerRunner.FlaggedAsync(
            new NamedArgumentAnalyzer(),
            $$"""class Caller { void Run() { {{call}}; } }""",
            this.TestContext.CancellationToken,
            AnalyzerRunner.Library(assemblyName: library, source: Library));
    }
}

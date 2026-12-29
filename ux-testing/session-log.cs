// The log that a persona agent keeps while it uses the site. It is an MCP server over stdio, and
// its tools are the only way to add to the log. So the log holds the agent's own words, and each
// expectation is on record before its result is known.
//
//   dotnet run ux-testing/session-log.cs -- <session folder> <browser output folder>
//
// The browser saves every screenshot to its output folder. A screenshot that the agent attaches to
// an entry is copied from there to the session's screenshots folder, and the rest can be thrown away.
//
// Each call adds a line to log.jsonl in that folder, then writes log.md again from all the lines.
// The agent can therefore stop and return later, in a new process, and carry on the same log.

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

if (args is not [var folder, var browserOutput])
{
    Console.Error.WriteLine("Usage: dotnet run ux-testing/session-log.cs -- <session folder> <browser output folder>");

    return 1;
}

var log = SessionLog.Open(folder: folder, browserOutput: browserOutput);
var utf8 = new UTF8Encoding(false);

using var input = new StreamReader(Console.OpenStandardInput(), utf8);
using var output = new StreamWriter(Console.OpenStandardOutput(), utf8) { AutoFlush = true, NewLine = "\n" };

while (await input.ReadLineAsync() is { } line)
{
    if (McpServer.Answer(line, log) is { } answer)
    {
        await output.WriteLineAsync(answer.ToJsonString());
    }
}

return 0;

/// <summary>What an action is. Only <see cref="Press"/> and <see cref="Open"/> count as steps.</summary>
internal enum ActionKind
{
    Press,
    Open,
    Fill,
    Outside,
    Other,
}

internal enum Outcome
{
    Expected,
    Unexpected,
    Nothing,
    Error,
}

/// <summary>What the page left the agent unsure of.</summary>
internal enum AmbiguityKind
{
    Next,

    Control,

    Now,

    When,

    Finished,
}

internal enum Completion
{
    Yes,
    No,
    Unsure,
}

/// <summary>One line of log.jsonl.</summary>
[JsonDerivedType(typeof(TaskStarted), "task-started")]
[JsonDerivedType(typeof(ActionPlanned), "action-planned")]
[JsonDerivedType(typeof(ActionDone), "action-done")]
[JsonDerivedType(typeof(AmbiguityMet), "ambiguity")]
[JsonDerivedType(typeof(BreakageSeen), "breakage")]
[JsonDerivedType(typeof(TaskFinished), "task-finished")]
[JsonDerivedType(typeof(NoteTaken), "note")]
internal abstract record Entry
{
    public DateTimeOffset At { get; init; } = DateTimeOffset.UtcNow;
}

internal sealed record TaskStarted : Entry
{
    public required string Task { get; init; }
}

internal sealed record ActionPlanned : Entry
{
    public required ActionKind Kind { get; init; }

    public required string Action { get; init; }

    public required string Evidence { get; init; }

    public required string Expected { get; init; }

    public string? Wanted { get; init; }

    public int? Fields { get; init; }
}

internal sealed record ActionDone : Entry
{
    public required Outcome Outcome { get; init; }

    public required string Happened { get; init; }

    public ScreenshotSet? Screenshots { get; init; }
}

internal sealed record AmbiguityMet : Entry
{
    public required AmbiguityKind Kind { get; init; }

    public required string Unsure { get; init; }

    public required string PageSays { get; init; }

    public ScreenshotSet? Screenshots { get; init; }
}

internal sealed record BreakageSeen : Entry
{
    public required string What { get; init; }

    public ScreenshotSet? Screenshots { get; init; }
}

internal sealed record TaskFinished : Entry
{
    public required Completion Finished { get; init; }

    public required string Reason { get; init; }

    public string? Result { get; init; }

    public ScreenshotSet? Screenshots { get; init; }
}

internal sealed record NoteTaken : Entry
{
    public required string TryingTo { get; init; }

    public required string Note { get; init; }
}

/// <summary>One screenshot, or a before and an after.</summary>
internal sealed record ScreenshotSet
{
    /// <summary>File names, without a folder.</summary>
    public required IReadOnlyList<string> Files { get; init; }

    public required string LookAt { get; init; }
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    UseStringEnumConverter = true)]
[JsonSerializable(typeof(Entry))]
internal sealed partial class EntryJson : JsonSerializerContext;

/// <summary>A mistake in a call. The agent reads the message and calls again.</summary>
internal sealed class RefusedException : Exception
{
    public RefusedException(string message)
        : base(message)
    {
    }
}

/// <summary>One session's entries, and the two files that hold them.</summary>
internal sealed class SessionLog
{
    private readonly string mFolder;

    private readonly string mBrowserOutput;

    private readonly List<Entry> mEntries = [];

    private SessionLog(string folder, string browserOutput)
    {
        mFolder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        mBrowserOutput = Path.GetFullPath(browserOutput);
    }

    private string LinesPath =>
        Path.Combine(mFolder, "log.jsonl");

    /// <summary>Opens the folder's log, with the entries from any earlier visit.</summary>
    public static SessionLog Open(string folder, string browserOutput)
    {
        var log = new SessionLog(folder: folder, browserOutput: browserOutput);

        if (File.Exists(log.LinesPath))
        {
            DropUnfinishedLine(log.LinesPath);

            log.mEntries.AddRange(File.ReadLines(log.LinesPath)
                .Select(line => JsonSerializer.Deserialize(line, EntryJson.Default.Entry)!));
        }

        return log;
    }

    /// <summary>Removes a last line that was cut short, which happens when the server is killed as it writes.</summary>
    private static void DropUnfinishedLine(string path)
    {
        var bytes = File.ReadAllBytes(path);
        var finished = bytes.AsSpan().LastIndexOf((byte)'\n') + 1;

        if (finished < bytes.Length)
        {
            Console.Error.WriteLine($"Removed an unfinished last line from {path}.");
            File.WriteAllBytes(path, bytes[..finished]);
        }
    }

    /// <summary>
    /// Adds an entry, and keeps its screenshots.
    /// Throws <see cref="RefusedException"/> when the entry is out of order or a screenshot doesn't exist.
    /// </summary>
    public void Add(Entry entry, ScreenshotSet? screenshots)
    {
        this.CheckOrder(entry);

        Directory.CreateDirectory(mFolder);

        if (screenshots is not null)
        {
            this.Keep(screenshots.Files);
        }

        File.AppendAllText(this.LinesPath, JsonSerializer.Serialize(entry, EntryJson.Default.Entry) + "\n");
        mEntries.Add(entry);

        File.WriteAllText(Path.Combine(mFolder, "log.md"), LogPage.Render(mEntries));
    }

    private void Keep(IReadOnlyList<string> files)
    {
        if (files.FirstOrDefault(f => !File.Exists(Path.Combine(mBrowserOutput, f))) is { } missing)
        {
            throw new RefusedException(
                $"""There is no screenshot named "{missing}". Take one without choosing a file name, then give the name that the browser reports.""");
        }

        var kept = Directory.CreateDirectory(Path.Combine(mFolder, "screenshots")).FullName;

        foreach (var file in files)
        {
            File.Copy(Path.Combine(mBrowserOutput, file), Path.Combine(kept, file), overwrite: true);
        }
    }

    private void CheckOrder(Entry entry)
    {
        var isInTask = mEntries.FindLast(e => e is TaskStarted or TaskFinished) is TaskStarted;
        var isActing = mEntries.FindLast(e => e is ActionPlanned or ActionDone) is ActionPlanned;

        var problem = entry switch
        {
            NoteTaken => null,
            TaskStarted when isInTask => "Call finish_task for the current task first.",
            TaskStarted => null,
            _ when !isInTask => "Call start_task first.",
            ActionPlanned or TaskFinished when isActing => "Call after_action for your last action first.",
            ActionDone when !isActing => "Call before_action before you act, then after_action once you see the result.",
            _ => null,
        };

        if (problem is not null)
        {
            throw new RefusedException(problem);
        }
    }
}

/// <summary>Writes the entries as Markdown.</summary>
internal static class LogPage
{
    public static string Render(IReadOnlyList<Entry> entries)
    {
        // A returning agent reads this page, so the title must not give away the persona's name.
        var page = new StringBuilder("# Log\n\nTimes are in UTC.\n");
        var starts = entries.Index().Where(e => e.Item is TaskStarted).Select(e => e.Index).ToList();

        foreach (var (index, start) in starts.Index())
        {
            var end = index + 1 < starts.Count ? starts[index + 1] : entries.Count;

            AppendTask(page, index + 1, [.. entries.Skip(start).Take(end - start)]);
        }

        var notes = entries.OfType<NoteTaken>().ToList();

        page.Append("\n## Notes\n\n");

        if (notes.Count == 0)
        {
            page.Append("None.\n");
        }

        foreach (var note in notes)
        {
            page.Append(CultureInfo.InvariantCulture, $"- {Clean(note.Note)} (Trying to: {Clean(note.TryingTo)})\n");
        }

        return page.ToString();
    }

    private static void AppendTask(StringBuilder page, int number, IReadOnlyList<Entry> entries)
    {
        var actions = entries.OfType<ActionPlanned>().ToList();
        var steps = actions.Count(a => a.Kind is ActionKind.Press or ActionKind.Open);
        var unexpected = entries.OfType<ActionDone>().Count(a => a.Outcome != Outcome.Expected);

        page.Append(CultureInfo.InvariantCulture, $"\n## Task {number}: {Clean(((TaskStarted)entries[0]).Task)}\n\n");

        if (entries.OfType<TaskFinished>().SingleOrDefault() is { } finish)
        {
            page.Append(CultureInfo.InvariantCulture, $"- **Agent thinks it finished:** {finish.Finished}. {Clean(finish.Reason)}\n");
            AppendItem(page, prefix: "- ", name: "Result", text: finish.Result);
            AppendScreenshots(page, "- ", finish.Screenshots);
        }
        else
        {
            page.Append("- **Agent thinks it finished:** Not recorded\n");
        }

        page.Append(CultureInfo.InvariantCulture, $"- **Steps:** {steps}\n");
        page.Append(CultureInfo.InvariantCulture, $"- **Fields filled in:** {actions.Sum(a => a.Fields ?? 0)}\n");
        page.Append(CultureInfo.InvariantCulture, $"- **Ambiguities:** {entries.OfType<AmbiguityMet>().Count()}\n");
        page.Append(CultureInfo.InvariantCulture, $"- **Unexpected results:** {unexpected}\n");

        var item = 0;

        foreach (var (index, entry) in entries.Index())
        {
            if (entry is not (ActionPlanned or AmbiguityMet or BreakageSeen))
            {
                continue;
            }

            item++;

            if (item == 1)
            {
                page.Append('\n');
            }

            // Lines under a list item are indented to where the item's own text starts.
            var nested = new string(' ', $"{item}. ".Length) + "- ";

            page.Append(CultureInfo.InvariantCulture, $"{item}. {entry.At:HH:mm:ss} ");

            switch (entry)
            {
                case ActionPlanned action:
                    page.Append(CultureInfo.InvariantCulture, $"**{action.Kind}:** {Clean(action.Action)}\n");
                    AppendItem(page, prefix: nested, name: "Wanted", text: action.Wanted);
                    AppendItem(page, prefix: nested, name: "Evidence", text: action.Evidence);
                    AppendItem(page, prefix: nested, name: "Expected", text: action.Expected);

                    if (entries.Skip(index).OfType<ActionDone>().FirstOrDefault() is { } done)
                    {
                        AppendItem(page, prefix: nested, name: Describe(done.Outcome), text: done.Happened);
                        AppendScreenshots(page, nested, done.Screenshots);
                    }
                    else
                    {
                        AppendItem(page, prefix: nested, name: "Happened", text: "Not recorded");
                    }

                    break;

                case AmbiguityMet ambiguity:
                    page.Append(CultureInfo.InvariantCulture, $"**Ambiguity, {Describe(ambiguity.Kind)}:** {Clean(ambiguity.Unsure)}\n");
                    AppendItem(page, prefix: nested, name: "Page says", text: ambiguity.PageSays);
                    AppendScreenshots(page, nested, ambiguity.Screenshots);

                    break;

                case BreakageSeen breakage:
                    page.Append(CultureInfo.InvariantCulture, $"**Looks broken:** {Clean(breakage.What)}\n");
                    AppendScreenshots(page, nested, breakage.Screenshots);

                    break;
            }
        }
    }

    private static void AppendItem(StringBuilder page, string prefix, string name, string? text)
    {
        if (text is not null)
        {
            page.Append(CultureInfo.InvariantCulture, $"{prefix}**{name}:** {Clean(text)}\n");
        }
    }

    private static void AppendScreenshots(StringBuilder page, string prefix, ScreenshotSet? screenshots)
    {
        if (screenshots is not null)
        {
            var links = screenshots.Files.Select(f => $"[{Clean(f)}](screenshots/{Uri.EscapeDataString(f)})");

            page.Append(
                CultureInfo.InvariantCulture,
                $"{prefix}**Look at:** {Clean(screenshots.LookAt)} ({string.Join(", ", links)})\n");
        }
    }

    private static string Describe(Outcome outcome)
    {
        return outcome switch
        {
            Outcome.Expected => "Happened, as expected",
            Outcome.Unexpected => "Happened, unexpected",
            Outcome.Nothing => "Nothing visible changed",
            Outcome.Error => "Error",
            _ => throw new ArgumentOutOfRangeException(nameof(outcome)),
        };
    }

    private static string Describe(AmbiguityKind kind)
    {
        return kind switch
        {
            AmbiguityKind.Next => "what to do next",
            AmbiguityKind.Control => "what a control will do",
            AmbiguityKind.Now => "what is happening now",
            AmbiguityKind.When => "when something will happen",
            AmbiguityKind.Finished => "whether it worked or is finished",
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
    }

    /// <summary>Puts text on one line, and escapes it so that Markdown shows it exactly as the agent wrote it.</summary>
    private static string Clean(string text)
    {
        var line = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var clean = new StringBuilder(line.Length);

        foreach (var character in line)
        {
            if (@"\`*_[]<>&~|".Contains(character))
            {
                clean.Append('\\');
            }

            clean.Append(character);
        }

        return clean.ToString();
    }
}

/// <summary>The part of the Model Context Protocol that a server with only tools needs.</summary>
internal static class McpServer
{
    private const int ParseError = -32700;

    private const int MethodNotFound = -32601;

    /// <summary>Answers one message. Returns null for a notification, because nothing is sent back.</summary>
    public static JsonObject? Answer(string line, SessionLog log)
    {
        JsonObject? message;

        try
        {
            message = JsonNode.Parse(line) as JsonObject;
        }
        catch (JsonException)
        {
            message = null;
        }

        if (message is null)
        {
            return Fail(null, ParseError, "Expected one JSON object on each line.");
        }

        if (message["id"] is not { } id)
        {
            return null;
        }

        var parameters = message["params"] as JsonObject;

        return Text(message["method"]) switch
        {
            "initialize" => Succeed(id, new JsonObject()
            {
                ["protocolVersion"] = Text(parameters?["protocolVersion"]) ?? "2025-06-18",
                ["capabilities"] = new JsonObject() { ["tools"] = new JsonObject() },
                ["serverInfo"] = new JsonObject() { ["name"] = "session-log", ["version"] = "1.0.0" },
            }),
            "ping" => Succeed(id, []),
            "tools/list" => Succeed(id, new JsonObject() { ["tools"] = LogTools.Describe() }),
            "tools/call" => Succeed(id, Call(parameters, log)),
            var method => Fail(id, MethodNotFound, $"No such method: {method}"),
        };
    }

    public static string? Text(JsonNode? node)
    {
        return node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
    }

    private static JsonObject Call(JsonObject? parameters, SessionLog log)
    {
        var isRefused = false;
        string text;

        try
        {
            LogTools.Call(Text(parameters?["name"]), new Arguments(parameters?["arguments"] as JsonObject ?? []), log);
            text = "Logged.";
        }
        catch (RefusedException refusal)
        {
            isRefused = true;
            text = $"Not logged. {refusal.Message}";
        }
        catch (Exception failure)
        {
            // Keep serving, because an agent that loses its log tools can't finish its session.
            Console.Error.WriteLine(failure);
            isRefused = true;
            text = $"Could not log this. {failure.Message}";
        }

        return new JsonObject()
        {
            ["content"] = new JsonArray(new JsonObject() { ["type"] = "text", ["text"] = text }),
            ["isError"] = isRefused,
        };
    }

    private static JsonObject Succeed(JsonNode id, JsonObject result)
    {
        return new JsonObject() { ["jsonrpc"] = "2.0", ["id"] = id.DeepClone(), ["result"] = result };
    }

    private static JsonObject Fail(JsonNode? id, int code, string message)
    {
        return new JsonObject()
        {
            ["jsonrpc"] = "2.0",
            ["id"] = id?.DeepClone(),
            ["error"] = new JsonObject() { ["code"] = code, ["message"] = message },
        };
    }
}

/// <summary>
/// The tools that the agent sees. Their descriptions are the agent's only instructions for keeping
/// the log, so they never mention the site or what a finding is.
/// </summary>
internal static class LogTools
{
    public static JsonArray Describe()
    {
        return
        [
            Tool(
                name: "start_task",
                description: "Start a task. Call this before anything else.",
                [Required(name: "task", description: "The task, in the words you were given.")]),
            Tool(
                name: "before_action",
                description: "Record what you are about to do, before you do it. Call it for every press, every page you open and every form you fill in, then act, then call after_action. Looking, scrolling and moving between controls need no record.",
                [
                    Choice<ActionKind>(
                        name: "kind",
                        description: "press: click, tap or use a key on a control. open: go to an address or go back. fill: fill in or choose something in one or more fields, without sending them. outside: something away from the browser, such as sending a message. other: anything else."),
                    Required(name: "action", description: "What you will do, naming the control or address as the page shows it."),
                    Required(name: "evidence", description: "The words or control on the page that led you to this. Quote them."),
                    Required(name: "expected", description: "What you expect to see afterwards."),
                    Optional(name: "wanted", description: "What you want to achieve, if the task leaves that to you."),
                    Number(name: "fields", description: "For fill only, and always given: how many fields you will fill in."),
                ]),
            Tool(
                name: "after_action",
                description: "Record what your last action did, once you have looked at the page again.",
                [
                    Choice<Outcome>(
                        name: "outcome",
                        description: "expected: what you expected happened. unexpected: something else happened. nothing: nothing visible changed. error: an error appeared."),
                    Required(name: "happened", description: "What changed on the page."),
                    .. Screenshots("Only when the outcome isn't expected."),
                ]),
            Tool(
                name: "ambiguity",
                description: "Record a point where the page leaves you unsure. Call it when the doubt arises, even if you then guess right.",
                [
                    Choice<AmbiguityKind>(
                        name: "kind",
                        description: "next: what to do next, because several controls seem to fit or none does. control: what a control will do. now: whether something is loading, waiting for someone else or not working. when: when something will happen. finished: whether it worked, or whether the task is finished."),
                    Required(name: "unsure", description: "What you are unsure of, with the possibilities you see."),
                    Required(name: "page_says", description: "What the page does say about it. Quote it, or say that it says nothing."),
                    .. Screenshots("Attach one."),
                ]),
            Tool(
                name: "looks_broken",
                description: "Record something that looks broken, such as cut-off or overlapping text.",
                [
                    Required(name: "what", description: "What looks broken, and where."),
                    .. Screenshots("Attach one."),
                ]),
            Tool(
                name: "finish_task",
                description: "End the task, whether you finished it or gave up.",
                [
                    Choice<Completion>(name: "finished", description: "Whether you think you finished it."),
                    Required(name: "reason", description: "How you know, or why you gave up."),
                    Optional(name: "result", description: "Anything the task asked you to find out or pass on, exactly as you found it."),
                    .. Screenshots("Attach one if you gave up."),
                ]),
            Tool(
                name: "note",
                description: "Record anything else that got in your way, such as something you wanted to do and couldn't, or a feature you looked for and didn't find.",
                [
                    Required(name: "trying_to", description: "What you were trying to do at the time."),
                    Required(name: "note", description: "What you noticed."),
                ]),
        ];
    }

    public static void Call(string? tool, Arguments arguments, SessionLog log)
    {
        var screenshots = arguments.Screenshots();

        Entry entry = tool switch
        {
            "start_task" => new TaskStarted() { Task = arguments.Required("task") },
            "before_action" => Plan(arguments),
            "after_action" => new ActionDone()
            {
                Outcome = arguments.Choice<Outcome>("outcome"),
                Happened = arguments.Required("happened"),
                Screenshots = screenshots,
            },
            "ambiguity" => new AmbiguityMet()
            {
                Kind = arguments.Choice<AmbiguityKind>("kind"),
                Unsure = arguments.Required("unsure"),
                PageSays = arguments.Required("page_says"),
                Screenshots = screenshots,
            },
            "looks_broken" => new BreakageSeen() { What = arguments.Required("what"), Screenshots = screenshots },
            "finish_task" => new TaskFinished()
            {
                Finished = arguments.Choice<Completion>("finished"),
                Reason = arguments.Required("reason"),
                Result = arguments.Optional("result"),
                Screenshots = screenshots,
            },
            "note" => new NoteTaken() { TryingTo = arguments.Required("trying_to"), Note = arguments.Required("note") },
            _ => throw new RefusedException($"There is no tool named {tool}."),
        };

        if (entry is ActionDone { Outcome: Outcome.Expected } && screenshots is not null)
        {
            throw new RefusedException("Leave out the screenshot, because the outcome was expected.");
        }

        log.Add(entry, screenshots);
    }

    private static ActionPlanned Plan(Arguments arguments)
    {
        var kind = arguments.Choice<ActionKind>("kind");
        var fields = arguments.Count("fields");

        if (kind == ActionKind.Fill != fields is not null)
        {
            throw new RefusedException("""Give "fields" when the kind is fill, and only then.""");
        }

        return new ActionPlanned()
        {
            Kind = kind,
            Action = arguments.Required("action"),
            Evidence = arguments.Required("evidence"),
            Expected = arguments.Required("expected"),
            Wanted = arguments.Optional("wanted"),
            Fields = fields,
        };
    }

    private static JsonObject Tool(string name, string description, IReadOnlyList<Parameter> parameters)
    {
        return new JsonObject()
        {
            ["name"] = name,
            ["description"] = description,
            ["inputSchema"] = new JsonObject()
            {
                ["type"] = "object",
                ["properties"] = new JsonObject(parameters.Select(p => KeyValuePair.Create<string, JsonNode?>(p.Name, p.Schema))),
                ["required"] = new JsonArray([.. parameters.Where(p => p.IsRequired).Select(p => JsonValue.Create(p.Name))]),
                ["additionalProperties"] = false,
            },
        };
    }

    private static Parameter Required(string name, string description)
    {
        return new Parameter()
        {
            Name = name,
            IsRequired = true,
            Schema = new JsonObject() { ["type"] = "string", ["description"] = description },
        };
    }

    private static Parameter Optional(string name, string description)
    {
        return Required(name: name, description: description) with { IsRequired = false };
    }

    private static Parameter Number(string name, string description)
    {
        return new Parameter()
        {
            Name = name,
            IsRequired = false,
            Schema = new JsonObject() { ["type"] = "integer", ["minimum"] = 1, ["description"] = description },
        };
    }

    private static Parameter Choice<T>(string name, string description)
        where T : struct, Enum
    {
        return new Parameter()
        {
            Name = name,
            IsRequired = true,
            Schema = new JsonObject()
            {
                ["type"] = "string",
                ["enum"] = new JsonArray([.. Arguments.Names<T>().Select(n => JsonValue.Create(n))]),
                ["description"] = description,
            },
        };
    }

    private static Parameter[] Screenshots(string when)
    {
        return
        [
            new Parameter()
            {
                Name = "screenshots",
                IsRequired = false,
                Schema = new JsonObject()
                {
                    ["type"] = "array",
                    ["items"] = new JsonObject() { ["type"] = "string" },
                    ["minItems"] = 1,
                    ["maxItems"] = 2,
                    ["description"] = $"{when} Give the file name that the browser reported when you took the screenshot. Give two for a before and after, when the change is the point.",
                },
            },
            Optional(name: "look_at", description: "What to look at in the screenshots. Always given with them."),
        ];
    }

    private sealed record Parameter
    {
        public required string Name { get; init; }

        public required bool IsRequired { get; init; }

        public required JsonObject Schema { get; init; }
    }
}

/// <summary>Reads a call's arguments. Each method throws <see cref="RefusedException"/> for one it can't use.</summary>
internal sealed class Arguments
{
    private readonly JsonObject mValues;

    public Arguments(JsonObject values)
    {
        mValues = values;
    }

    /// <summary>The names that a choice accepts.</summary>
    public static IEnumerable<string> Names<T>()
        where T : struct, Enum
    {
        return Enum.GetNames<T>().Select(n => n.ToLowerInvariant());
    }

    public string Required(string name)
    {
        return this.Optional(name) ?? throw new RefusedException($"""
            "{name}" is missing.
            """);
    }

    /// <summary>Returns null when the argument is missing or blank.</summary>
    public string? Optional(string name)
    {
        if (mValues[name] is not { } node)
        {
            return null;
        }

        var text = McpServer.Text(node) ?? throw new RefusedException($"""
            "{name}" must be text.
            """);

        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    public T Choice<T>(string name)
        where T : struct, Enum
    {
        var text = this.Required(name);

        return Names<T>().Contains(text)
            ? Enum.Parse<T>(text, ignoreCase: true)
            : throw new RefusedException($"""
                "{name}" must be one of: {string.Join(", ", Names<T>())}.
                """);
    }

    /// <summary>Returns null when the argument is missing.</summary>
    public int? Count(string name)
    {
        return mValues[name] switch
        {
            null => null,
            JsonValue value when value.TryGetValue<int>(out var count) && count > 0 => count,
            _ => throw new RefusedException($"""
                "{name}" must be a whole number above zero.
                """),
        };
    }

    /// <summary>Returns null when the call has no screenshots.</summary>
    public ScreenshotSet? Screenshots()
    {
        var lookAt = this.Optional("look_at");

        if (mValues["screenshots"] is not { } node)
        {
            return null;
        }

        // The browser may report a path, so only the file name is used.
        var files = (node as JsonArray)?
            .Select(f => Path.GetFileName(McpServer.Text(f)?.Replace('\\', '/')))
            .ToList();

        if (files is not { Count: 1 or 2 } || files.Any(string.IsNullOrWhiteSpace))
        {
            throw new RefusedException("""
                "screenshots" must be a list of one or two file names.
                """);
        }

        return new ScreenshotSet()
        {
            Files = files!,
            LookAt = lookAt ?? throw new RefusedException("""Say what to look at in the screenshots, in "look_at"."""),
        };
    }
}

# WhatYouSay

Blazor Server, EF Core, SQLite. Next development plan: [Live feedback and presentation](docs/plans/live-feedback-plan.md). Original design and build history: [Original plan](docs/plans/original-plan.md). Testing the site with personas: [UX testing](ux-testing/README.md).

This file is for general advice, not a log of changes. It has broad descriptions and important points. Don't describe something here that could be a comment in a code file.

Guidance that only applies to one part of the tree lives beside it, and is loaded when files there are in play. Put a new rule in the narrowest file it holds for; this one is for what crosses projects.

| File | Covers |
|---|---|
| [WhatYouSay/AGENTS.md](WhatYouSay/AGENTS.md) | Services, entities, migrations, invariants that span the domain |
| [WhatYouSay.Web/AGENTS.md](WhatYouSay.Web/AGENTS.md) | UI rules, interactive components, CSS |

## Projects

| Project | Contents |
|---|---|
| `WhatYouSay` | Entities, `WhatYouSayContext`, migrations, `Auth`, seed data |
| `WhatYouSay.Web` | Blazor Server front end and the summariser REST API |
| `WhatYouSay.Tests` | References `WhatYouSay` only, never the web project |
| `WhatYouSay.Analyzers` | The repository's own code style rules, as Roslyn analyzers. `Directory.Build.props` applies them to the other projects and to the file-based apps. |
| `WhatYouSay.Analyzers.Tests` | Runs the analyzers over small pieces of source |
| `runner` | `runner.cs`, the presenter's live summary runner: a .NET 10 file-based app with no package references, which the web project embeds and serves at `/runner.cs`. Not in the solution, so check it with `dotnet build runner/runner.cs`. It must also build outside the repo. |
| `ux-testing` | Scenarios and personas for testing the site, and `session-log.cs`, the file-based app that agents log with. Not in the solution, so check it with `dotnet build ux-testing/session-log.cs`. |

## Code style

`.editorconfig` enforces the mechanical parts as build errors via `EnforceCodeStyleInBuild`, and `WhatYouSay.Analyzers` adds rules that no existing analyzer covers.

- Blank line between every property.
- Prefix instance members with `this.` — but not fields.
- Instance fields take an `m` prefix: `private bool mIsDisposed;`
- Static fields take an `s` prefix: `private static readonly FrozenSet<string> sNames = ["x"];`
- `const` stays PascalCase, unprefixed.
- Expression bodies suit a single value or a single call. Anything longer — a chained LINQ query especially — gets braces. Judgement, not enforced.
- An expression body always starts on the line after the `=>`. No exceptions.
- A wrapped parameter list closes on its own line, at the declaration's indent.
- Object initializers keep the constructor parentheses: `new Thing() { ... }`, never `new Thing { ... }`.
- Trailing commas everywhere they are legal: object, collection and array initializers, collection expressions, switch expressions, enums.
- Prefer `required` properties with `init` over constructor parameters, including on records. Positional records get miswired silently when several parameters share a type.
- Favour immutable types wherever they fit: `record` for data, `init` over `set`, `readonly` fields, `ImmutableArray<T>` or `FrozenSet<T>` for static tables, `IReadOnlyList<T>` on anything a caller should not mutate. EF entities and Blazor `[SupplyParameterFromForm]` / `[Inject]` properties are the exceptions — both need settable properties.
- Don't manually wrap text in md files.
- Don't use primary constructors. It makes it bothersome to know what a variable is, as there'll be no m prefix on the name.

## Analyzers

Address every analyzer diagnostic, including `Info`/suggestion-level ones that don't fail the build (`MSTESTxxxx`, `CAxxxx`, `IDExxxx`). Take the suggested fix rather than suppressing it. Note that .editorconfig isn't fully fleshed out and so if a suggestion doesn't make sense and isn't explicitly decided on, query with the user.

## Comments

Follow [docs/writing.md](docs/writing.md) for comments, doc comments and docs. [docs/glossary.md](docs/glossary.md) lists the project's terms.

## Finishing work

Every piece of work ends with a writing pass, as described in [docs/writing.md](docs/writing.md#the-writing-pass). That includes each work item from a plan, and anything else before it goes back to a person for review.

- Do the pass last, once no more changes are expected, over every comment, doc comment and doc the work added or changed.
- If the pass changes code, build and test again.
- Say in the hand-back summary that the pass was done, and list any reasons you added that the author should confirm.
- For a plan's work item, also update the plan: tick the item in its table, add implementation notes to its breakdown, and add a progress log entry with the date and time.

Each plan has a project key, and its work items are numbered from it, such as LF-1 in the live feedback plan. Refer to work by that ID in docs, commit messages and pull requests, but not in code comments.

## Packages

All versions live in `Directory.Packages.props`. Projects carry bare `PackageReference` entries with no `Version` attribute.

## Telemetry

**One `ActivitySource` per assembly**. Start spans with the `Start()` extension.

## Tests

- MSTest on Microsoft.Testing.Platform. `global.json` opts into MTP mode for `dotnet test`.
- MTP flags, not VSTest flags: `--report-trx` not `--logger trx`, `--no-banner` not `--nologo`, `--coverage` not `--collect`. A VSTest flag is forwarded to the test app unrecognised and fails the run as "Zero tests ran", exit 5.
- `Parallelize(Scope = ExecutionScope.MethodLevel)`, so every test must be parallel-safe: no shared database, no shared static state, no ordering dependencies.
- Real SQLite and real migrations. No mocking, no UI tests.

## Commands

```bash
dotnet test
```

```bash
dotnet run --project WhatYouSay.Web
```

## Development data

Seeded on startup: four topics, admin password `letmein`, summariser tokens `dev-retro`, `dev-lunch`, `dev-company`, `dev-diary`. The retro carries a published summary with reactions on it, including two objections, so the admin editor has something to show.

The summariser API names the topic in the path and takes the token in an `Authorization: Bearer` header, so the two vary independently. Start at `/api/topics/{code}/ai-summary-start`, which returns the whole job as plain text.

```bash
curl -H "Authorization: Bearer dev-retro" http://localhost:5286/api/topics/spr47ab/ai-summary-start
```

The runner takes the token from `WHATYOUSAY_TOKEN`. Seeded topics are reviewed, so switch one to live on its admin page first. `--claude` points it at any executable that answers like `claude -p --output-format json`, such as a stub.

```bash
WHATYOUSAY_TOKEN=dev-lunch dotnet run runner/runner.cs -- --site http://localhost:5286 --topic lunch42 --preflight
```

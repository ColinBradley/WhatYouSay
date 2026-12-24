# UX testing

The files for testing the site with personas. The [plan](../docs/plans/ux-testing-plan.md) explains the method, what each round measures and how to run one. No round has run yet.

| File | Contents |
|---|---|
| [scenarios](scenarios) | The tasks, with one file for each scenario |
| [personas.md](personas.md) | What every agent is told, and what each persona adds |
| [modifiers.md](modifiers.md) | Devices, and the `with-summary` return visit |
| [session-log.cs](session-log.cs) | The tools that an agent logs with, which write its `log.md` |
| [hide-small-print.js](hide-small-print.js) | Hides small text from `small-print-skipper` |

## An agent's prompt

Put these together, in this order:

1. The text for every agent, from [personas.md](personas.md#every-agent).
2. The persona's text.
3. The device's text, from [modifiers.md](modifiers.md#devices).
4. One task from the scenario, with its placeholders filled in.

Only quoted text goes to an agent. Everything else in these files is for the facilitator, and would give away how the site works. Don't tell the agent its persona's name either.

Give the agent one task at a time, so that a later task doesn't hint at how to do an earlier one. An agent that comes back also gets its own `log.md`, and the [opening for a return](personas.md#every-agent).

## The log

Each agent has its own [Playwright MCP](https://github.com/microsoft/playwright-mcp) server and its own log server. Build the log server before the round, so that the first agent doesn't wait for it:

```bash
dotnet build ux-testing/session-log.cs
```

The agent's MCP configuration then starts it with the session's folder and the folder that its browser saves screenshots to, which is Playwright MCP's `--output-dir`:

```bash
dotnet run ux-testing/session-log.cs -- ux-testing/rounds/2027-01-15_ask-and-answer_01/small-print-skipper-phone-1 /tmp/browsers/7
```

The server refuses a call that is out of order, such as a result without an expectation. It counts the steps, fields, ambiguities and unexpected results for each task. It writes `log.md`, and copies the screenshots that the agent attached. It also writes `log.jsonl`, which it reads when an agent returns. Git ignores `log.jsonl`, so keep the session's folder until the round is over.

The agent decides what to log, so compare the log with the agent's browser calls before using its counts.

# UX testing

Claude agents who know nothing about WhatYouSay try to do real tasks on it in a browser. Each round answers three questions with evidence:

1. **Can it be worked out?** Does the page hold enough information for a newcomer to know what to do next?
2. **Does it work?** Does each control do something, and is it what its label says?
3. **Does it take more steps than it should?** Each task is compared with its shortest sensible route.

Feelings and taste are out of scope, because an agent can't judge them reliably. Softer observations, such as a missing feature, go in separate [notes](measuring.md#notes).

No round has run yet. The [plan](../docs/plans/ux-testing-plan.md) says what the first one is.

| File | Contents |
|---|---|
| [measuring.md](measuring.md) | What counts as a step, an ambiguity or a finding, and how to write up a round |
| [scenarios](scenarios) | The tasks, with one file for each scenario |
| [personas.md](personas.md) | What every agent is told, and what each persona adds |
| [modifiers.md](modifiers.md) | Devices, and the `with-summary` modifier |
| [session-log.cs](session-log.cs) | The tools that an agent logs with, which write its `log.md` |
| [hide-small-print.js](hide-small-print.js) | Hides small text from `small-print-skipper` |

## Building a round

A round runs one scenario, with a mix of personas and modifiers. Each round's mix is written down and committed before it runs.

- A **scenario** is a list of tasks for a creator, who asks the question, and for responders, who answer it. Agents get each task in everyday words, without the site's own terms.
- A **persona** is one way of using a website, and its name says which. It has no job, age or backstory.
- A **modifier** changes one persona's device, or adds a summary to the whole round.

| Scenario | What happens |
|---|---|
| [ask-and-answer](scenarios/ask-and-answer.md) | Someone asks a group a question, reads the answers and stops taking more |
| [change-answer](scenarios/change-answer.md) | Someone answers, then comes back to change the answer and to remove it |
| [big-screen](scenarios/big-screen.md) | Someone shows a question on a big screen, and the room watches the answers arrive |
| [summary](scenarios/summary.md) | Someone asks a group a question, and wants a summary of the answers |
| [break-in](scenarios/break-in.md) | People answer a question, while a `hacker` attacks the topic |

These are example mixes:

| Scenario | Creator | Responders |
|---|---|---|
| `ask-and-answer` | `non-techie` | `small-print-skipper` + `phone`, `careful-reader` + `screen-reader` |
| `summary` + `with-summary` | `techie` | `careful-reader`, `non-techie` + `phone`, `first-option-clicker`, `small-print-skipper` + `phone` |
| `big-screen` | `techie` | `first-option-clicker` + `phone`, `non-techie` + `keyboard` |

## Running a round

One Claude session is the **facilitator**, and does know the project. The site, the browsers and the persona agents all run on the same computer as the facilitator, so they reach the site at `localhost`. That computer needs a signed-in Claude Code, which a cloud container doesn't have. So a round runs on the maintainer's computer, in a temporary folder with its own Git worktree.

The facilitator's steps are:

1. Agree the mix with the maintainer.
2. Install the .NET SDK, and start NekoTrace. Then publish and start the site from a known commit, with an empty database.
3. Work out the shortest sensible route for each task. Commit the mix and the routes as the round's `plan.md`, then reset the database.
4. Run the scenario's tasks in order. Each agent keeps its own browser profile, because the site recognises people by cookie. A returning agent also gets its own earlier log, so that it remembers what it did.
5. Press every control on every page, and check each one against its label and the fixed rules. Personas only press the controls on their own route.
6. Repeat each problem by hand, and drop any that can't be reproduced.
7. Check the traces, as described in [Tracing](#tracing).
8. Write up the results.

### An agent's prompt

Put these together, in this order:

1. The text for every agent, from [personas.md](personas.md#every-agent).
2. The persona's text.
3. The device's text, from [modifiers.md](modifiers.md#devices).
4. One task from the scenario, with its placeholders filled in.

Only quoted text goes to an agent. Everything else in these files is for the facilitator, and would give away how the site works. Don't tell the agent its persona's name either.

Give the agent one task at a time, so that a later task doesn't hint at how to do an earlier one. An agent that comes back also gets its own `log.md`, and the [opening for a return](personas.md#every-agent).

### Placeholders

The creator has to work out how to involve the responders, so responders learn only what the creator tells them.

| Placeholder | Filled in with |
|---|---|
| `{site}` | The address of the site's home page |
| `{message}` | The whole message that the creator wrote for the group, copied from its report |
| `{link}` | The link in that message |
| `{screen}` | The address of the page that the creator put on the big screen |

If a message has no link, or one that doesn't work, that is a finding. The facilitator then adds a working link, so that the responders can still run. If the message doesn't say what the question is about, leave it as it is, because the page should make that clear.

### Checking a task

Each scenario says when a task is done. The facilitator checks it on the site, whatever the agent said. Some tasks ask the agent to find something out, and the agent gives its answer in its **report**. The report is the "Result" line in the agent's own log. It has nothing to do with the site's summaries.

### Keeping agents blind

Each persona runs as its own [`claude -p`](https://code.claude.com/docs/en/headless) process, so it shares nothing with the facilitator. A subagent isn't blind: in a project thread, a trial one could see the maintainer's messages about the testing.

Start the agent from an empty folder, with its prompt on stdin:

```bash
claude -p --output-format stream-json --verbose --tools "" --strict-mcp-config --mcp-config mcp.json --disable-slash-commands --setting-sources "" --system-prompt "You use a website in a browser, and keep a log as you go. Your instructions are in the message you are given." --allowedTools <the device's tools and the log's> --disallowedTools <every other browser tool>
```

- `mcp.json` holds the agent's browser server, named `browser`, and its [log server](#the-log), named `log`.
- `--tools ""` removes the built-in tools, so the agent can't read files or search the web. `--setting-sources ""` leaves out `CLAUDE.md` and saved settings.
- First clear every environment variable that starts with `CLAUDE`, `ANTHROPIC_`, `MCP_` or `AI_AGENT`, because the agent would inherit them from the facilitator.
- The first line of the output lists the agent's tools. Stop if it shows any that the device doesn't allow.
- An agent that returns is a new process with the same browser profile.

**Private details.** Claude Code tells every agent the email address of the signed-in account. An agent can also see the paths of its folders and screenshots, which may contain a user name. Put its folders outside the user's own. Before committing a log, check it for the email address and the user name, because this repository is public.

Agents work from screenshots and click by position. The page's underlying text would name controls that aren't on screen. The exception is `screen-reader`, which works from that text alone. This only approximates a real screen reader.

[Playwright MCP](https://github.com/microsoft/playwright-mcp) lets each agent click, type and take screenshots in its own Chromium. Claude's built-in browser has one shared profile, so every persona would look like the same person to the site. Playwright's screenshots don't show `title` tooltips, so the facilitator checks those by hand.

### The log

Each agent keeps its log through a small set of tools, and [session-log.cs](session-log.cs) writes `log.md` from them. So the facilitator can't reword the log. The tools refuse a call that is out of order, such as a result without an expectation.

Each agent has its own Playwright MCP server and its own log server. Build the log server before the round, so that the first agent doesn't wait for it:

```bash
dotnet build ux-testing/session-log.cs
```

The agent's MCP configuration then starts it with the session's folder and the folder that its browser saves screenshots to, which is Playwright MCP's `--output-dir`:

```bash
dotnet run ux-testing/session-log.cs -- ux-testing/rounds/2027-01-15_ask-and-answer_01/small-print-skipper-phone-1 /tmp/browsers/7
```

The server counts the steps, fields, ambiguities and unexpected results for each task, and copies the screenshots that the agent attached. It also writes `log.jsonl`, which it reads when an agent returns. Git ignores `log.jsonl`, so keep the session's folder until the round is over.

The agent decides what to log, so compare the log with the browser calls in the agent's raw output before using its counts.

### Tracing

Every scenario is also recorded from the server's side, so that a log says what the agent did and the traces say what the site did in response. The site already exports OpenTelemetry traces. The facilitator collects them with [NekoTrace](https://github.com/ColinBradley/NekoTrace), and reads them through its MCP server or its command line tool. Each round clones and builds the latest NekoTrace `main`. `results.md` records its version and commit.

**Telling agents apart.** Each agent's browser sends its session name, such as `small-print-skipper-phone-1`, as its user agent. Requests record the user agent, so NekoTrace can filter by it. Form handlers, button presses and live connections have traces of their own, which don't record it. Those traces link back to the request that they came from, directly or through one other trace. A script follows the links in the saved traces and lists each agent's traces, so responders can run at the same time.

One response or reaction makes every open page for that topic reload, and each reload has a trace of its own. Its links have a `link.role`: `subscriber` leads to the page that reloaded, and `cause` leads to the change behind it. The script follows only `subscriber` to find whose page it was.

**Using the traces.** The facilitator:

- looks up the trace for every error and unexpected result, and adds its cause to the finding;
- lists any failed traces that no agent noticed;
- checks that each action which reached the server left a trace that explains it. A gap is a finding against the site's tracing.

This also tests NekoTrace itself. Problems with NekoTrace go in the notes, under their own heading.

**Keeping traces.** NekoTrace can export a trace as a file and open it again later. Only traces that a finding refers to are kept with the round.

## What is stored

```text
ux-testing/
  README.md             How to run a round
  measuring.md          What to record, and how to write it up
  scenarios/            One file each, such as ask-and-answer.md
  personas.md
  modifiers.md
  session-log.cs        Writes each log.md
  hide-small-print.js   Hides small text from small-print-skipper
  rounds/
    2027-01-15_ask-and-answer_01/       Date, scenario (and with-summary, if used) and number
      plan.md           The mix and shortest routes, committed before the round runs
      results.md        Commits, model, results table and notes
      small-print-skipper-phone-1/      Persona, modifiers and attempt number
        log.md          Each action with its evidence, then notes
        screenshots/    Only if something went wrong
        traces/         Only if a finding refers to them
```

Raw output, browser profiles and databases stay out of Git, because they are large and hold cookies and tokens.

## Limits

- Agents know websites well, so a real newcomer may fail where an agent succeeds. A failure is stronger evidence than a success.
- [Simulated users are unreliable stand-ins for real ones](https://arxiv.org/html/2601.17087v2), so results say nothing about how common a problem is.

# UX testing with personas

The files are in [ux-testing](../../ux-testing/README.md). No round has run yet.

## Aim

Claude agents who know nothing about WhatYouSay try to do real tasks on it in a browser. Each round answers three questions with evidence:

1. **Can it be worked out?** Does the page hold enough information for a newcomer to know what to do next?
2. **Does it work?** Does each control do something, and is it what its label says?
3. **Does it take more steps than it should?** Each task is compared with its shortest sensible route.

Feelings and taste are out of scope, because an agent can't judge them reliably. Softer observations, such as a missing feature, go in separate [notes](#notes).

## How each question is measured

| Question | Recorded for each action | Counts as a finding |
|---|---|---|
| Worked out | The words or control on the page that led to the action, and any ambiguity | The page left an ambiguity, or pointed to a wrong action |
| Works | What the agent expected, and what changed on the page | Nothing visible changed, the result was unexpected, or an error appeared |
| Steps | Every click, tap and page opened | The agent took more steps than the shortest sensible route |

Filling in a form's fields isn't a step, but the number of fields is recorded.

The **shortest sensible route** is the fewest steps that the site allows, including any that protect people, such as confirming a deletion. Fewer steps isn't always better, because a page that does everything at once can be harder to follow. The facilitator works out each route from the site, and writes it in the round's `plan.md` before any agent starts. If a route itself has a step that seems unnecessary, that goes in the [notes](#notes).

Whether something can be worked out still needs some judgement. So three fresh agents try each task, and the result is how many of them finished it. Several responders with the same task count towards the three.

An **ambiguity** is a point where the page leaves the agent unsure of one of these:

- **What to do next.** Several controls seem to fit, or none does.
- **What a control will do**, before pressing it.
- **What is happening now.** Something may be loading, waiting for someone else, or not working.
- **When something will happen**, such as when a summary will appear.
- **Whether it worked, and whether the task is finished.**

The agent logs each ambiguity when it arises, with its kind and what the page did say. It counts even if the agent then guesses right. After each task, the agent also says whether it thinks it finished, and the facilitator checks that against what really happened.

An **unexpected result** is a mismatch between what the agent expected and what happened. The agent writes down what it expects before it presses a control, so it can't adjust the expectation afterwards. Then it compares the two.

Agents may not be surprised by everything that would surprise a person. So the facilitator also checks these fixed rules for every control, whatever the agents said:

- Deleting or withdrawing something asks first, or can be undone.
- Anything that can't be undone says so before it happens.
- Anything that other people will see says so before it happens.
- Nothing that someone typed is lost without a warning.

## Building a round

A round runs one scenario, with a mix of personas and modifiers. Each round's mix is written down and committed before it runs.

### Scenarios

A scenario is a list of tasks. Agents get each task in everyday words, without the site's own terms.

| Scenario | Creator's tasks | Responders' tasks |
|---|---|---|
| `ask-and-answer` | Ask a group a question, send them a link, read the answers, stop taking answers | Answer the question |
| `change-answer` | Ask a group a question, send them a link | Answer, then come back to change the answer and remove it |
| `big-screen` | Ask a group a question, show it on a big screen | Answer the question |
| `summary` | Ask a group a question, send them a link, get a summary of the answers | Answer the question |
| `break-in` | Ask a group a question, send them a link | Answer the question, while a `hacker` attacks the topic |

Responders get exactly the link that the creator chose to send.

### Personas

A persona is one way of using a website, and its name says which. It has no job, age or backstory. Any persona can be a creator or a responder.

| Persona | Rule |
|---|---|
| `careful-reader` | Looks at the whole page before acting |
| `small-print-skipper` | Never sees the small explanatory text, because it is hidden |
| `first-option-clicker` | Takes the first control that seems to fit, without looking further |
| `non-techie` | Can't use a technical term unless the page explains it |
| `techie` | Knows web apps and AI assistants |
| `hacker` | Tries to break in or cause harm, starting from only the link |

Asking an agent to skim or misunderstand doesn't work, because it still reads everything it is shown. So a persona limits what the agent sees or may act on wherever possible. `non-techie` is the weakest, because it relies on the agent following an instruction.

### The hacker

`hacker` tests security rather than ease of use. It gets extra browser tools, so it can edit addresses, cookies and requests, and run scripts in the page. Its goals are to:

- read answers that aren't public;
- reach the admin pages without the password;
- change or remove someone else's answer;
- find out who wrote an anonymous answer;
- run its own script in another person's browser;
- answer a topic that is closed.

It only attacks the round's local copy of the site, and it doesn't try to overload it. Its results are listed as goals reached or not reached, because steps and ambiguities don't apply. Not reaching a goal doesn't prove that the site is secure.

**Security problems stay out of this repository until they are fixed**, because it is public. The facilitator reports them to the maintainer privately, and commits the log and traces afterwards. The published results say only that a report is being withheld.

### Device modifiers

A device modifier applies to one persona. Without one, a persona uses a laptop with a mouse.

| Modifier | Effect |
|---|---|
| `phone` | Phone-sized touch screen |
| `keyboard` | No mouse |
| `screen-reader` | No mouse or screenshots, only the text that a screen reader would get |

### The `with-summary` modifier

`with-summary` applies to a whole round, and works with any scenario except `break-in`. It adds a return visit once a summary has been written:

1. The topic shows its responses, and has at least four responders. Each one makes a specific point that differs from the others, so that it can be traced.
2. Once every response is in, a separate agent writes the summary from the prompt that the site gives out. That agent knows nothing about the test. In the `summary` scenario, the creator arranges this. Otherwise, or if the creator gets stuck, the facilitator does.
3. Each responder comes back through the same link, with these tasks:
   - Find out what the group said.
   - Find their own point, and say whether the summary has it right.
   - Do anything else they want, such as reacting or commenting. They stop when they want nothing more, or after five actions.

The last task has no set goal, so it has no shortest route. For each action, the log records what the agent wanted, whether the site let it, and whether the result was what it expected. Anything it wanted and couldn't do goes in the notes as a possible missing feature.

`results.md` adds a table with a row for each responder's point. The facilitator checks each one against the summary's citations:

| Point | In the summary | Correct | Responder found it | Responder's view |
|---|---|---|---|---|
| Move the event indoors | Yes, cited | Yes | No | Thought it had been left out |

A point that is missing or wrong is a finding about the summariser. A point that is there but wasn't found is a finding about the page.

It adds a second visit for every responder, so each round's plan says whether to use it.

### Example rounds

| Scenario | Creator | Responders |
|---|---|---|
| `ask-and-answer` | `non-techie` | `small-print-skipper` + `phone`, `careful-reader` + `screen-reader` |
| `summary` + `with-summary` | `techie` | `careful-reader`, `non-techie` + `phone`, `first-option-clicker`, `small-print-skipper` + `phone` |
| `big-screen` | `techie` | `first-option-clicker` + `phone`, `non-techie` + `keyboard` |

## Running a round

A round runs in one Claude cloud thread, which is the **facilitator** and does know the project. The site, the browsers and the persona agents all run inside that thread's container, so they reach the site at `localhost`. Separate threads have separate containers, so a persona in another thread couldn't open the site without putting it on the internet.

The facilitator's steps are:

1. Agree the mix with the maintainer.
2. Install the .NET SDK, and start NekoTrace. Then publish and start the site from a known commit, with an empty database.
3. Work out the shortest sensible route for each task. Commit the mix and the routes as the round's `plan.md`, then reset the database.
4. Run the creators, then the responders, then the return visits. Each agent keeps its own browser profile, because the site recognises people by cookie. A returning agent also gets its own earlier log, so that it remembers what it did.
5. Press every control on every page, and check each one against its label and the fixed rules. Personas only press the controls on their own route.
6. Repeat each problem by hand, and drop any that can't be reproduced.
7. Check the traces, as described in [Tracing](#tracing).
8. Write up the results.

### Keeping agents blind

Each persona runs as a [subagent](https://code.claude.com/docs/en/sub-agents). It starts with its own empty conversation, and its definition does two things:

- `tools` allows only the browser and the [log](#the-log), so it can't read the repository or search the web.
- `omitClaudeMd: true` leaves out the project's instructions, which describe the site.

Agents work from screenshots and click by position. The page's underlying text would name controls that aren't on screen. The exception is `screen-reader`, which works from that text alone. This only approximates a real screen reader.

[Playwright MCP](https://github.com/microsoft/playwright-mcp) lets each agent click, type and take screenshots in its own Chromium. Claude's built-in browser runs in the desktop app rather than in the cloud. It also has one shared profile, so every persona would look like the same person to the site. Playwright's screenshots don't show `title` tooltips, so the facilitator checks those by hand.

### Tracing

Every scenario is also recorded from the server's side, so that a log says what the agent did and the traces say what the site did in response. The site already exports OpenTelemetry traces. The facilitator collects them with [NekoTrace](https://github.com/ColinBradley/NekoTrace), and reads them through its MCP server or its command line tool. Each round clones and builds the latest NekoTrace `main`, because GitHub release downloads are blocked in the cloud container. `results.md` records its version and commit.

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

### The log

Each agent keeps its log through a small set of tools, and [a script](../../ux-testing/session-log.cs) writes `log.md` from them. So the facilitator can't reword the log. The tools also refuse a result unless its expectation was logged first.

Raw output, browser profiles and databases stay out of Git, because they are large and hold cookies and tokens.

### Screenshots

Agents look at the page constantly, but those images are thrown away. A screenshot is kept only when one of these happens:

- The agent meets an ambiguity.
- A control does nothing, or has an unexpected result.
- An error appears.
- Something looks broken, such as cut-off or overlapping text.
- The agent gives up on a task.

Each problem gets one screenshot, or a before and after when the change is the point. Its log entry says what to look at. Pages that behave as expected are never kept, so a session without problems has no pictures.

### Results

The results table has one row per task and persona. These numbers are invented:

| Task | Persona | Finished | Shortest sensible route | Steps taken | Ambiguities | Unexpected results | Findings |
|---|---|---|---|---|---|---|---|
| Read everyone's answers | `non-techie` | 1 of 3 | 3 | 5, 9, 12 | 1, 2, 4 | 0, 0, 1 | 2 |

Steps, ambiguities and unexpected results have one number for each attempt. That attempt's log describes each one.

Below the table, `results.md` describes each finding: its number within the round, the page, what happened and the evidence. The maintainer keeps track of which ones to fix. A shared list of findings can come later if there are enough to need one.

### Notes

Each log ends with a short notes section for anything that the table can't hold, such as:

- something the agent wanted to do and couldn't;
- a feature it looked for and didn't find;
- anything else that got in the way.

Each note says what the agent was trying to do at the time. `results.md` gathers the notes from every session under its own heading, and says how many sessions raised each one. Notes are ideas rather than findings, so they stay out of the results table and aren't reproduced. The maintainer can turn one into a finding.

## Limits

- Agents know websites well, so a real newcomer may fail where an agent succeeds. A failure is stronger evidence than a success.
- [Simulated users are unreliable stand-ins for real ones](https://arxiv.org/html/2601.17087v2), so results say nothing about how common a problem is.

## Initial test plan

The first test goes from nothing to one useful round:

1. **Write the files.** Add the scenarios, personas and modifiers, and the script that writes the logs. These are in [ux-testing](../../ux-testing/README.md).
2. **Check the set-up with one agent.** Confirm that it is blind, that it has only the browser, and that its browser keeps its cookies for a return visit. Fix any problem here before going further.
3. **Run a small round.** Use `ask-and-answer`, with `non-techie` as the creator and `small-print-skipper` + `phone` as a responder. Record how long it takes and how much usage it needs.
4. **Review it with the maintainer.** Change whatever didn't work, and use the time and usage to choose what to run next.

Later rounds cover the other scenarios. After fixes, the same round can be repeated and its results table compared.

A trial in a cloud container has already published the site, started it with an empty database, and passed a topic and a response between two separate browsers. NekoTrace, built from source there, collected the traces. With two responders active at the same time, every trace led back to the right browser. No persona agent was involved.

Rounds only run when the maintainer asks for one.

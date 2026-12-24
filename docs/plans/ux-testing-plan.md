# UX testing with personas

Project key: **UX**. Work items are numbered UX-1 to UX-5. Nothing here is built or run yet.

## Outcome

Claude agents play ordinary people who have never heard of WhatYouSay. Each one has a reason to use the site, tries to do it in a real browser, and says what they think along the way, such as "Oh, I couldn't find this." Several of them share a topic: one person creates it, and others only respond.

Each round of testing leaves diaries, screenshots and a list of findings in this repository, so that rounds can be compared over time.

## Requirements

| Area | Direction |
|---|---|
| Who | Personas with different demographics, technical levels and aims. |
| What they do | Real tasks, such as creating a topic and filling in responses. |
| Shared topics | Several personas can use one topic, and some only respond. |
| Prior knowledge | None. Personas start blind. Power users may come later. |
| Records | Markdown in Git, with pictures that personas take along the way. |
| Feedback | In the persona's own voice, as a normal user would give it. |

## Terms

| Term | Meaning |
|---|---|
| Persona | A fictional person, described in one file. |
| Scenario | A situation that brings one or more personas to the site, with each one's goal. |
| Session | One persona's visit to the site. |
| Round | A set of sessions against one version of the site. |
| Facilitator | The agent that starts the site, runs the sessions and writes up the findings. It knows the project. Personas never see its notes. |

## Personas

Each persona file says who the person is, what device they use, how they behave and when they give up. Behaviour is written as specific habits, because "low technical level" alone leaves the agent to act out a stereotype. For example: "Doesn't recognise icons without words" or "Never scrolls past a form's button."

This is the proposed first cast:

| Persona | Device | Confidence | Role | Habits |
|---|---|---|---|---|
| Maureen, 67, village hall committee | Tablet | Low | Organiser | Reads everything, and fears pressing the wrong thing. |
| Tariq, 34, warehouse team lead | Laptop | Medium | Organiser | In a hurry, and skips explanations. |
| Elin, 28, conference speaker | Laptop | High | Organiser | Expects things to work first time in front of an audience. |
| Dennis, 72, Maureen's neighbour | Phone | Low | Responder | Wary of unfamiliar links and of giving his name. |
| Chloe, 19, student and fair volunteer | Phone | High | Responder | Skims, and leaves quickly. |
| Agnieszka, 45, on Tariq's team | Phone | Medium | Responder | English is her second language. Doubts that anonymous means anonymous. |
| Rob, 39, on Tariq's team | Laptop | Medium | Responder | Regrets what he wrote and wants to change it. |
| Sunita, 52, in Elin's audience | Laptop, keyboard and screen reader | High | Responder | Moves by headings and labels, never by mouse. |

## Scenarios

| Scenario | Organiser | Responders | What happens |
|---|---|---|---|
| Summer fair | Maureen | Dennis, Chloe | The committee wants ideas for the fair. Maureen comes back later to see what people said. |
| Shift rota | Tariq | Agnieszka, Rob | Tariq wants honest views on the rota without names. Rob returns to change his answer. |
| Conference talk | Elin | Sunita, Chloe | Elin wants questions from the room and something to show on the big screen. |

Chloe is in two scenarios. She starts blind in each, with no memory of the other.

Goals use the persona's words and never the site's. "Find out what everyone wants at the fair" is a goal. "Create a topic" gives away the site's vocabulary. The persona's prompt has no page names, steps or hints.

### What we want to learn

These questions guide the write-up. Personas never see them.

- Does the home page explain what the site is for?
- Can an organiser create a topic, and do they understand the choices about names, visibility and the admin password?
- Does the organiser share the right link?
- Can a responder answer from a link alone, and do they trust what happens to their answer?
- Can a responder find, change and withdraw an answer later?
- Can an organiser find and read the responses?
- What does an organiser make of the empty summary and "Connect a summariser"?

## How a round works

1. **Start the site.** The facilitator publishes a build from a known commit and runs it locally with a new, empty database. It doesn't use the development data, because example topics would teach personas what the site is for. The live site is never used.
2. **Organisers go first.** Each one gets the site's address and their goal. At the end, the facilitator asks what they would send to the others.
3. **Responders follow.** Each one receives the organiser's message word for word. If the organiser shared the wrong link, responders get the wrong link. The facilitator records that as a finding, then sends the right link so that the scenario can continue.
4. **People return.** Organisers come back to read the answers, and some responders come back to change theirs. Each persona keeps their own browser profile, because the site recognises responders and admins by cookie.
5. **Debrief.** The facilitator asks every persona the same questions, listed below.
6. **Write up.** The facilitator checks each problem in the browser and records the findings.

An organiser can't get a summary without connecting an AI assistant. The persona tries first, and wherever they stop is a finding. The facilitator then connects one, playing the helpful colleague, so that the return visits have a summary to read.

### During a session

- Before each action, the persona says what they see, what they expect and what they will do.
- They take a picture when something confuses, pleases or stops them, and at the end.
- They give up when their patience runs out. Patience is counted in screens without progress, such as "three screens", because an agent has no useful sense of time passing.
- A fixed limit on turns also ends any session that gets stuck.
- They invent all names, answers and passwords. No real person's details are used.

### Debrief questions

1. What do you think this site is for?
2. Did you do what you came to do?
3. What was the most annoying or confusing part?
4. Was there anything you looked for and couldn't find?
5. Was anything better than you expected?
6. Would you use it again, and what would you tell a friend about it?

## Keeping personas blind

A persona that has read this repository isn't blind. An agent started inside the repository, including a subagent, may load its `AGENTS.md` or read its files. So each persona runs as a separate `claude -p` process:

- It starts in an empty folder outside the repository.
- It has browser tools only: no files, shell, web search or memory.
- Its system prompt is the persona and the session rules, and nothing about the project.
- Its browser is a [Playwright MCP](https://github.com/microsoft/playwright-mcp) server with its own profile.

The relevant [Claude Code options](https://code.claude.com/docs/en/cli-reference) are `--system-prompt-file`, `--tools ""`, `--strict-mcp-config`, `--mcp-config` and `--max-turns`. `--bare` also skips personal instructions and memory, but it [needs an API key](https://code.claude.com/docs/en/headless#start-faster-with-bare-mode) rather than a subscription login. UX-1 has to find a way to skip them on a subscription, or use a key.

### Seeing the page as the persona would

Playwright MCP normally describes a page to the agent as structured text. That text names every control, including ones that are off screen, so a sighted persona would find things too easily.

- **Sighted personas** work from screenshots of the visible part of the page. They click by position and have to scroll. Playwright MCP supports this with `--caps=vision` and `--snapshot-mode none`, and the tools that read or search the page's text are denied.
- **Sunita** works from the structured text and the keyboard. This is only an approximation of a screen reader.

Screenshots can't show the browser's own tooltips. The site uses `title` tooltips to explain disabled controls, so the facilitator checks any complaint about an unexplained disabled control by hand.

## What is stored

```text
ux-testing/
  README.md                  How to run a round, and a list of rounds
  findings.md                Every finding from every round, with its status
  personas/maureen.md
  scenarios/summer-fair.md
  prompts/                   Session rules and debrief questions
  rounds/2027-01-15/
    README.md                Commit, model, settings, cast, and a one-page summary
    maureen/
      diary.md               What Maureen said and did, with pictures inline
      screenshots/01-home.png
```

- **A script writes the diary from the session's output.** It copies the persona's words unchanged, so the facilitator can't tidy up what they said.
- **Round folders don't change once merged.** Only `findings.md` is updated later.
- **Only screenshots that a diary shows are kept.** The aim is under 10 MB a round, because Git keeps every image permanently.
- **Raw output, browser profiles and databases stay out of Git.** They are large, and they contain cookies and summariser tokens.

A diary entry looks like this. The content is invented:

```markdown
### 4. Looking for the answers

![The fair's page after Maureen came back](screenshots/04-back-again.png)

I thought everyone's ideas would be here, but it says there's no summary yet. I don't know what that means. Did nobody reply? I'll try "Admin", though that sounds like it's for somebody else.
```

## Findings

Each finding has a permanent number, such as UXF-12, and records:

- what happened, with links to the diary entries and who was affected;
- how bad it was: **blocked**, **struggled** or **annoyed**;
- whether the facilitator could reproduce it;
- a status: open, fixed, won't fix or not a problem.

Things that worked well are listed in the round's summary, so that a later change doesn't lose them.

The facilitator keeps observation apart from opinion. "Dennis opened three pages and didn't find the form" is evidence. "Dennis would like a bigger button" is a suggestion. Colin decides what to change, and fixes are ordinary pull requests that name the finding.

## Limits

Personas find candidate problems. They don't show how common a problem is or what real people prefer.

- **Agents aren't the people they play.** One study found that [simulated users are unreliable proxies for real ones](https://arxiv.org/html/2601.17087v2), more polite than real people, and worse for some demographic groups. A persona's age or background never supports a claim about that group.
- **Agents report problems that aren't real.** A comparison of [AI and human usability evaluation](https://arxiv.org/html/2507.02306v1) found false and repeated issues. This is why findings are reproduced and merged.
- **Agents know websites well.** They may get past something that would stop a real beginner. A persona's success is weaker evidence than a persona's failure.
- **Results vary between sessions.** One better session doesn't prove that a fix worked.

The researchers behind [UXAgent](https://arxiv.org/html/2504.09407v3), a similar system, also say that agents are not meant to replace human participants. Even one or two real people trying the same scenarios would show how far to trust the personas.

## Work items

Each item is its own pull request.

| ID | Deliverable | Depends on |
|---|---|---|
| UX-1 | Set-up: start a clean site, run one blind persona, and write its diary | None |
| UX-2 | Persona, scenario and prompt files for the first cast | None |
| UX-3 | Pilot: the summer fair scenario only | UX-1, UX-2 |
| UX-4 | First full round: all three scenarios | UX-3 |
| UX-5 | Repeat round after fixes, with the same cast starting blind again | UX-4 |

**UX-1 is finished when** a test persona can use the site but can't say what WhatYouSay is before opening it, has no tools except the browser, and leaves a readable diary. Check that a published build serves its styles and scripts over plain HTTP on the local machine.

**UX-3 is finished when** the diaries read like people rather than testers, and the time and usage of each session are recorded. Change the prompts here, before the full round. Nothing is known yet about what a round costs.

## Choices to confirm

These are the defaults unless Colin says otherwise.

| Choice | Default | Reason |
|---|---|---|
| Patience limits | Included | Without them, an agent keeps trying long after a person would leave. |
| Where rounds run | Colin's computer | It is already set up to run the site and Claude Code. |
| Where findings live | `findings.md`, not GitHub issues | Everything stays in one history. |
| Who starts a round | Colin, by asking | Rounds use Claude allowance, so nothing runs on a schedule. |

## Later

- Power users, who are given knowledge of the site before they start.
- Topics with many responders at the same time.
- Other languages and right-to-left pages.

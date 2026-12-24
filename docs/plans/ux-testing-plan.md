# UX testing with personas

Project key: **UX**. Nothing here is built or run yet.

## Aim

Claude agents who know nothing about WhatYouSay try to do real tasks on it in a browser. Each round answers three questions with evidence:

1. **Can it be worked out?** Does the page hold enough information for a newcomer to know what to do next?
2. **Does it work?** Does each control do something, and is it what its label says?
3. **How many steps does it take?** The ideal is one.

Feelings, taste and overall impressions are out of scope, because an agent can't judge them reliably.

## How each question is measured

| Question | Recorded for each action | Counts as a finding |
|---|---|---|
| Worked out | The words or control on the page that led to the action | Nothing on the page pointed to the right action, or something pointed to a wrong one |
| Works | What the agent expected, and what changed on the page | Nothing visible changed, the result didn't match the label, or an error appeared |
| Steps | Every click, tap and page opened | The shortest route takes more than one step, or the agent took more than the shortest route |

Filling in a form's fields isn't a step, but the number of fields is recorded. The facilitator works out the shortest route from the site itself.

Whether something can be worked out still needs some judgement. So three fresh agents try each task, and the result is how many of them finished it.

## Tasks

Agents get the goal in everyday words, without the site's own terms.

| Task | Starts from |
|---|---|
| Ask a group a question | Home page |
| Send the others a link where they can answer | The new topic |
| Answer the question | The link that was sent |
| Change an answer, then remove it | The same link, later |
| Read everyone's answers | The organiser's browser, later |
| Stop taking answers | The organiser's browser, later |
| Show the question on a big screen | The organiser's browser |
| Get a summary of the answers | The organiser's browser |

## Personas

A persona sets what the agent has to work with. It doesn't ask the agent to act out an age or a mood.

| Persona | Role | Device | Knows |
|---|---|---|---|
| Maureen, 67, village hall committee | Organiser | Tablet | Everyday websites only |
| Elin, 28, conference speaker | Organiser | Laptop | Web apps and AI assistants |
| Dennis, 72, villager | Responds only | Phone | Links and simple forms |
| Agnieszka, 45, at Elin's talk | Responds only | Phone | Web apps, with English as a second language |
| Sunita, 52, at Elin's talk | Responds only | Laptop, keyboard only | Web apps |

Maureen and Dennis share one topic. Elin, Agnieszka and Sunita share another. Responders get exactly the link that the organiser chose to send.

## Running a round

A **facilitator** agent, which does know the project, runs each round:

1. Start a local copy of the site from a known commit, with an empty database.
2. Run the organisers, then the responders, then the return visits. Each persona keeps their own browser profile, because the site recognises people by cookie.
3. Press every control on every page, and record any that do nothing visible or not what they say. Personas only press the controls on their own route.
4. Repeat each problem by hand, and drop any that can't be reproduced.
5. Write up the results.

### Keeping agents blind

Each persona runs as a separate `claude -p` process, in an empty folder outside the repository. It has a browser and no other tools. Agents started inside the repository could read about the site.

Agents work from screenshots and click by position. The page's underlying text would name controls that aren't on screen. Sunita's agent also works from screenshots, but only has the keyboard.

[Playwright MCP](https://github.com/microsoft/playwright-mcp) provides the browser. Its screenshots don't show `title` tooltips, so the facilitator checks those by hand.

## What is stored

```text
ux-testing/
  README.md             How to run a round
  findings.md           Every finding, with its status
  personas.md
  tasks.md
  rounds/2027-01-15/
    README.md           Commit, model and results table
    maureen-1/
      log.md            Each action, with its evidence
      screenshots/
```

A script writes `log.md` from the agent's output, so the facilitator can't reword it. Raw output, browser profiles and databases stay out of Git, because they are large and hold cookies and tokens.

The results table has one row per task. These numbers are invented:

| Task | Finished | Shortest route | Steps taken | Findings |
|---|---|---|---|---|
| Read everyone's answers | 1 of 3 | 3 | 5, 9, 12 | UXF-4 |

A finding has a number, the page, what happened, the evidence and a status. Colin decides which ones to fix.

## Limits

- Agents know websites well, so a real newcomer may fail where an agent succeeds. A failure is stronger evidence than a success.
- [Simulated users are unreliable stand-ins for real ones](https://arxiv.org/html/2601.17087v2), so results say nothing about an age group or any other group.

## Work items

| ID | Deliverable |
|---|---|
| UX-1 | Set-up: a clean site, one blind agent and its log |
| UX-2 | Persona and task files |
| UX-3 | Pilot with Maureen and Dennis, which also measures time and usage |
| UX-4 | First full round |
| UX-5 | Repeat after fixes, and compare the results tables |

UX-1 has to find how to run an agent without personal instructions or memory on a subscription. `--bare` skips them, but it [needs an API key](https://code.claude.com/docs/en/headless#start-faster-with-bare-mode).

Rounds run on Colin's computer, and only when Colin asks for one.

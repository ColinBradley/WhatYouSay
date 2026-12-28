# Measuring

What each round records, and how it is written up. The [README](README.md) says how to run one.

## What is recorded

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

## Screenshots

Agents look at the page constantly, but those images are thrown away. A screenshot is kept only when one of these happens:

- The agent meets an ambiguity.
- A control does nothing, or has an unexpected result.
- An error appears.
- Something looks broken, such as cut-off or overlapping text.
- The agent gives up on a task.

Each problem gets one screenshot, or a before and after when the change is the point. Its log entry says what to look at. Pages that behave as expected are never kept, so a session without problems has no pictures.

## Results

The results table has one row per task and persona. These numbers are invented:

| Task | Persona | Finished | Shortest sensible route | Steps taken | Ambiguities | Unexpected results | Findings |
|---|---|---|---|---|---|---|---|
| Read everyone's answers | `non-techie` | 1 of 3 | 3 | 5, 9, 12 | 1, 2, 4 | 0, 0, 1 | 2 |

Steps, ambiguities and unexpected results have one number for each attempt. That attempt's log describes each one.

Below the table, `results.md` describes each finding: its number within the round, the page, what happened and the evidence. The maintainer keeps track of which ones to fix. A shared list of findings can come later if there are enough to need one.

## Notes

Each log ends with a short notes section for anything that the table can't hold, such as:

- something the agent wanted to do and couldn't;
- a feature it looked for and didn't find;
- anything else that got in the way.

Each note says what the agent was trying to do at the time. `results.md` gathers the notes from every session under its own heading, and says how many sessions raised each one. Notes are ideas rather than findings, so they stay out of the results table and aren't reproduced. The maintainer can turn one into a finding.

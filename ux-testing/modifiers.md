# Modifiers

## Devices

A device applies to one persona. Quoted text goes to the agent. The options and tools are for Playwright MCP, and were checked against version 0.0.88.

Every browser also gets:

- `--user-agent` with the session's name, such as `small-print-skipper-phone-1`, so that traces show whose requests they are;
- `--user-data-dir` with a folder of its own, so that the site recognises the agent when it returns;
- `--output-dir` with a folder of its own, for screenshots. Give the folder a neutral name such as `7`, because the browser tells the agent where each screenshot went.

These tools are allowed on every device: `browser_navigate`, `browser_navigate_back`, `browser_tabs`, `browser_press_key`, `browser_type` and `browser_wait_for`.

### Laptop

The default, when a persona has no device modifier.

> You are on a laptop with a mouse. Take a screenshot to see the page, and click by position. To type, click a field first, then type into the target `:focus`. Scroll to see the rest of a page.

- Options: `--viewport-size 1366x768 --caps vision --snapshot-mode none`
- Extra tools: `browser_take_screenshot`, `browser_mouse_click_xy`, `browser_mouse_move_xy` and `browser_mouse_wheel`

### `phone`

> You are on a phone with a touch screen. Take a screenshot to see the page, and tap by position. To type, tap a field first, then type into the target `:focus`. Scroll to see the rest of a page.

- Options: `--mobile --caps vision --snapshot-mode none`
- Extra tools: `browser_take_screenshot`, `browser_mouse_click_xy` and `browser_mouse_wheel`

### `keyboard`

> You are on a laptop without a mouse. Take a screenshot to see the page. Move and press controls with keys such as Tab, Shift+Tab, Enter, Space and the arrows. To type, move to a field first, then type into the target `:focus`.

- Options: `--viewport-size 1366x768 --snapshot-mode none`
- Extra tools: `browser_take_screenshot`

### `screen-reader`

> You can't see the screen. Take a snapshot to get the page as a screen reader would read it. Move and press controls with keys such as Tab, Shift+Tab, Enter, Space and the arrows. To type, move to a field first, then type into the target `:focus`. You have no screenshots, so leave them out of your log.

- Options: `--viewport-size 1366x768`
- Extra tools: `browser_snapshot`

## `with-summary`

Applies to a whole round, and works with any scenario except `break-in`. Each responder returns once a summary has been written.

`big-screen` has [its own version](scenarios/big-screen.md#with-with-summary), where the summary updates on the wall while people answer. There, only [Before the round](#before-the-round) and [Writing the summary](#writing-the-summary) apply.

In `change-answer`, the summary and the return visit come after the answers are changed and before they are removed. Otherwise there would be nothing to summarise.

### Before the round

- Have at least four responders.
- Add this to the creator's first task, because responders can only check the summary against answers that they can read:

  > Everyone in the group should be able to read all the answers.

- Add one of these to each responder's first task, so that each point can be traced to one person. Write more in the same way if the question is a different one.

  > Your answer should say that the meeting should move to the morning.

  > Your answer should say that the notes should go out the same day.

  > Your answer should say that the first ten minutes are always wasted on waiting for people.

  > Your answer should say that new people never get a chance to speak.

### Writing the summary

Once every answer is in, or whenever the wall needs a new version in `big-screen`, a separate agent writes the summary from the prompt that the site gives out. It gets only that prompt, and a tool that can make requests to the site. In the `summary` scenario, the creator arranges this. Otherwise, or if the creator gets stuck, the facilitator does.

### The return visit

Each responder comes back through the same link, in the same browser profile, with its own log.

| Task | Done when |
|---|---|
| "You answered a question here earlier: {link}. Go back and find out what the group said overall, and report it." | The responder's report matches the summary |
| "Find the point that you made, and report whether the summary has it right." | The responder's report agrees with the facilitator's own check of the citations |
| "Do anything else you want to here. Stop when you want nothing more, or after five actions. Say what you want to achieve before each one." | There is no set goal, so nothing to check |

The last task has no shortest route. Its log has a "Wanted" line for each action.

For each action, the log records what the agent wanted, whether the site let it, and whether the result was what it expected. Anything it wanted and couldn't do goes in the [notes](measuring.md#notes) as a possible missing feature.

### The points table

`results.md` adds a table with a row for each responder's point. The facilitator checks each one against the summary's citations:

| Point | In the summary | Correct | Responder found it | Responder's view |
|---|---|---|---|---|
| Move the event indoors | Yes, cited | Yes | No | Thought it had been left out |

A point that is missing or wrong is a finding about the summariser. A point that is there but wasn't found is a finding about the page.

This adds a second visit for every responder, so each round's plan says whether to use it.

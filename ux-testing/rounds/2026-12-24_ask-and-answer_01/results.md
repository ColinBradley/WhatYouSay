# Results

All four tasks were finished. The round found four problems with the site, and two of them each cost the creator an extra step. With one attempt each, the numbers say nothing about how often a problem happens.

- **Site commit:** `65fc57a`
- **Model:** `claude-opus-5-5`
- **NekoTrace:** 0.5.0, commit `1439937`

| Task | Persona | Finished | Shortest sensible route | Steps taken | Ambiguities | Unexpected results | Findings |
|---|---|---|---|---|---|---|---|
| Ask the question | `non-techie` | 1 of 1 | 3 | 4 | 1 | 0 | 1 |
| Answer it | `small-print-skipper` + `phone` | 1 of 1 | 2 | 2 | 0 | 0 | None |
| Read the answers | `non-techie` | 1 of 1 | 3 | 3 | 1 | 1 | None |
| Stop more answers | `non-techie` | 1 of 1 | 3 | 4 | 1 | 0 | 2, 3 |

- The responder's shortest route is 2 steps, because the creator's message linked straight to the respond page.
- The log of the last task says 5 steps and 1 unexpected result. Its first entry is an address that the agent logged and then decided not to open, so the table leaves it out.

## Findings

Each one was repeated by hand.

### 1. A new topic doesn't say what to send people

After "Create topic", the creator sees the topic page with "Respond", "Present" and "Admin". Nothing says which address to share, and there is no way to copy one. The creator opened "Respond" only to get its address, which was the extra step.

### 2. "Close" looks as if it might need "Save settings"

"Close" works immediately, but "Save settings" is further down the same panel. The creator went back to the topic page to check that the topic had closed, which was the extra step.

### 3. Unsaved work is lost without a warning

This breaks a fixed rule. No agent met it, but it happens in at least these places:

- **Admin page.** Each button saves only its own part and reloads the page. Pressing "Close" clears text typed under "Guidance", and a changed tick for "Show the raw responses beside the summary".
- **New topic page.** Following a link clears the whole form.
- **Respond page.** Pressing "Edit" or "Write a new response" clears an answer that is half written.

### 4. Saving on the admin page gives no confirmation

"Save settings", "Save presentation" and "Save guidance" do save, but no message says so. The page only scrolls to the top of the section. No agent pressed them in this round.

## Other checks

- **Fixed rules.** "Delete" and "Withdraw" ask first, and say that they can't be undone.
- **The missing password prompt.** The creator expected "Admin" to ask for the password. That is the one unexpected result, and it is by design: the browser that made the topic stays signed in for 12 hours.
- **Only one answer.** The creator wondered where the other answers were. The round had one responder, so this isn't about the site.
- **Traces.** The round made 144 traces, and none failed. Every action that reached the server left one. Only a `POST /_blazor/disconnect` couldn't be matched to an agent, because it has no links and Chrome's own user agent.

## Notes

No agent logged a note.

## How the round went

The agents ran for about 2 minutes and cost $0.77 at list prices. The whole round took about 6 minutes, without the facilitator's own usage.

- **More responders.** One is too few for the creator's later tasks to feel real.
- **Actions that never happen.** An agent can log an action and then change its mind, which inflates its counts. The log tool needs a way to say so.
- **Scrolls** aren't logged, as intended.

### NekoTrace

- User secrets override environment variables. On a computer that has them, traces from the round are saved to the user's own folder instead of the round's.
- It listens on every network address, not only `localhost`.

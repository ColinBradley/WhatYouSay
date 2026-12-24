# ask-and-answer, round 1

The first round. It is small on purpose, to find out how a round goes and what it costs.

- **Scenario:** [ask-and-answer](../../scenarios/ask-and-answer.md)
- **Site commit:** `e38514d`
- **Model:** `claude-opus-5-5`
- **Creator:** `non-techie` on a laptop, one attempt
- **Responder:** `small-print-skipper` + `phone`, one attempt
- **`with-summary`:** no

One attempt each can show that something goes wrong, but not how often.

## Shortest sensible routes

A step is a press or a page opened.

| Order | Who | Route | Steps |
|---|---|---|---|
| 1 | Creator | Open the home page, press "New topic", press "Create topic" | 3 |
| 2 | Responder | Open the topic page, press "Respond", press "Submit" | 3 |
| 3 | Creator | Open the topic page, press "Admin", press "Responses" | 3 |
| 4 | Creator | Open the topic page, press "Admin", press "Close" | 3 |

- In task 2, the route is 2 steps if the creator's message links straight to the respond page.
- In task 3, the route is 1 step if the creator chose to show the raw responses, because they are then on the topic page.
- The creator's browser stays signed in as admin for 12 hours, so no route includes the password.

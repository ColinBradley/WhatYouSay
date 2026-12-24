# big-screen

Someone shows a question on a big screen, and the people in the room answer it.

Quoted text goes to the agent. "Done when" is for the facilitator, who checks it on the site.

| Order | Who | Task | Done when |
|---|---|---|---|
| 1 | Creator | "Use {site} to ask a room full of people what the next event should be about." | A topic asks the question |
| 2 | Creator | "Everyone is in the room now, and your screen is on the wall for them to see. Show them the question, so that they can answer it from their own phones. Leave it on the screen when you finish." | The creator's page shows the question, and a QR code or an address that leads to it |
| 3 | Responder | "A screen on the wall shows a question, and you scanned the code beside it. It opened {link}. Answer the question." | One new answer is stored, and it says what the agent meant |

The facilitator reads `{link}` from the QR code on the creator's screen, because agents can't scan one. If the screen has only an address, say so in the task instead. If it has neither, that is a finding, and the facilitator supplies a link that works.

Keep the creator's page open while the responders answer. Then check that their answers arrive on it, if it was set to show them.

`{site}` works as it does in [ask-and-answer](ask-and-answer.md).

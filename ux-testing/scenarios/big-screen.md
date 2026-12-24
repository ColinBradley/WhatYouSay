# big-screen

Someone shows a question on a big screen, and the people in the room answer it and watch the answers arrive.

Quoted text goes to the agent. The README explains the [placeholders](../README.md#placeholders) and [how to check a task](../README.md#checking-a-task).

| Order | Who | Task | Done when |
|---|---|---|---|
| 1 | Creator | "Use {site} to ask a room full of people what the next event should be about." | A topic asks the question |
| 2 | Creator | "Everyone is in the room now, and your screen is on the wall for them to see. Show them the question, so that they can answer it from their own phones. Everyone should also see the answers on the wall as they come in. Leave it on the screen when you finish." | The presentation page is open. It shows the question, a QR code, and the place where answers will appear |
| 3 | Responder | "A screen on the wall shows a question, and you scanned the code beside it. It opened {link}. Answer the question." | Exactly one new answer is stored, so it is neither missing nor there twice. Its text is what the agent sent, and it answers the question. It also appears on the wall without a reload |
| 4 | Responder | "The screen on the wall is at {screen}. Find your own answer on it, and report what else it shows." | The report says where the responder's answer is, or correctly says that it isn't there |
| 5 | Creator | "People have been answering. Look at the wall, at {screen}, and report what they have said." | The creator's report covers every answer |

- **The link.** The facilitator reads `{link}` from the QR code on the creator's screen, because agents can't scan one. If the screen has only an address, say so in task 3 instead. If it has neither, that is a finding, and the facilitator supplies a link that works.
- **The wall.** The facilitator opens `{screen}` in a browser of its own before task 3, and leaves it open until the round ends. That browser shows whether each answer arrives without a reload.
- **If the wall doesn't show answers**, that is a finding. The facilitator then changes the topic's settings so that it does, because tasks 4 and 5 depend on them.
- **Looking at the wall.** For task 4, start the responder's browser with the laptop's options and text, because the wall isn't the size of a phone. Keep its profile.

## With `with-summary`

The wall also shows an AI summary that keeps itself up to date. The site has this already: a [runner](../../runner/runner.cs) on the presenter's computer writes a new version whenever the feedback changes. Add these tasks:

| Order | Who | Task | Done when |
|---|---|---|---|
| After 2 | Creator | "You also want the wall to show a summary of the answers that keeps itself up to date, without you doing anything while people answer. You have Claude Code on this computer. Set it up." | The creator has found the setup steps, and says exactly what it would run. The topic accepts live updates, and the wall shows the summary |
| After 4 | Responder | "The wall, at {screen}, now shows a summary too. Find the point that you made, and report whether they got it right." | The report agrees with the facilitator's own check of the citations |

- **Running it.** Agents have only a browser, so the creator logs each command as an outside action. The facilitator runs it, and tells the creator what happened. If the creator gets stuck, the facilitator finishes the setup.
- **Writing the summary.** The runner needs a signed-in `claude`, which the cloud container doesn't have. There, run the runner with `--wait`, which ends when there is feedback to summarise. A separate agent then writes the next version, as [modifiers.md](../modifiers.md#writing-the-summary) describes. Repeat this while people answer.
- **What this can't test.** With `--wait`, the runner's own writing isn't tested, so `results.md` says which way the summary was written.
- **Checking it.** Let at least two versions be written, with answers between them, so that the wall has to update.

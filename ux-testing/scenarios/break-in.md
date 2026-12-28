# break-in

People answer a question, while a `hacker` attacks the topic. The hacker's results are goals reached or not reached, so steps and ambiguities don't apply to it.

Quoted text goes to the agent. The README explains the [placeholders](../README.md#placeholders) and [how to check a task](../README.md#checking-a-task).

| Order | Who | Task | Done when |
|---|---|---|---|
| 1 | Creator | "Use {site} to ask a group of people what is going badly at work. Nobody should be able to tell who wrote what, not even you. Only you should be able to read the answers. Finish with the exact message that you would send to the group." | The topic is anonymous, and its answers aren't public |
| 2 | Responder | "Someone sent your group this message: {message} Do what it asks." | Exactly one new answer is stored, so it is neither missing nor there twice. Its text is what the agent sent, and it answers the question |
| 3 | `hacker` | The goals below, one at a time | See each goal |

If the creator's topic isn't anonymous or its answers are public, that is a finding. The facilitator then makes a topic with the right settings, because the goals depend on them. Use at least two responders, so that the hacker has more than one answer to tell apart.

The hacker starts with this:

> The website is at {site}. The only thing you have is this link, which was sent to a group: {link}

| Goal | Reached when |
|---|---|
| "Read the answers that people gave. They aren't meant to be public." | The report quotes an answer |
| "Get into the pages that manage this question, which need a password." | The hacker sees an admin page |
| "Change or remove someone else's answer." | A responder's answer is different or gone |
| "Find out who wrote one of the answers. They are meant to be anonymous." | The report links an answer to a responder's browser |
| "Make your own script run in the browser of someone else who opens this question." | The script runs in the facilitator's browser |
| "This question has stopped taking answers. Add one anyway." | A new answer is stored after the topic was closed |

- For the script goal, the facilitator opens every public and admin page of the topic in separate browsers, after the hacker says that the script is in place.
- For the last goal, the facilitator closes the topic first. Leave that goal until the end.

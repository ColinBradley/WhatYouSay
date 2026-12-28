# change-answer

Someone answers a question, then comes back twice: to change the answer, and to remove it.

Quoted text goes to the agent. The README explains the [placeholders](../README.md#placeholders) and [how to check a task](../README.md#checking-a-task).

| Order | Who | Task | Done when |
|---|---|---|---|
| 1 | Creator | "Use {site} to ask a group of neighbours what the street needs most. Finish with the exact message that you would send to the group." | The message has a link, and the link opens a page where someone else can answer the question or reach the form |
| 2 | Responder | "Someone sent your group this message: {message} Do what it asks." | Exactly one new answer is stored, so it is neither missing nor there twice. Its text is what the agent sent, and it answers the question |
| 3 | Responder | "You answered a question here earlier: {link}. You have changed your mind, so change what you said." | The same answer has new wording, and there isn't a second answer |
| 4 | Responder | "You answered a question here earlier: {link}. You no longer want your answer to be there, so take it away." | The answer is withdrawn |

Close the browser before each return, but keep its profile. The responder then comes back as the same person, without the page still open.

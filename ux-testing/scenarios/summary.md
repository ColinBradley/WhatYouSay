# summary

Someone asks a group a question, and wants a summary of the answers.

Quoted text goes to the agent. The README explains the [placeholders](../README.md#placeholders) and [how to check a task](../README.md#checking-a-task).

| Order | Who | Task | Done when |
|---|---|---|---|
| 1 | Creator | "Use {site} to ask a group of people what they would change about their monthly meeting. Finish with the exact message that you would send to the group." | The message has a link, and the link opens a page where someone else can answer the question or reach the form |
| 2 | Responder | "Someone sent your group this message: {message} Do what it asks." | Exactly one new answer is stored, so it is neither missing nor there twice. Its text is what the agent sent, and it answers the question |
| 3 | Creator | "The group has answered. Get a short summary of what they all said, on the same website. You also have an AI assistant that you can send messages to, and it can open web addresses." | A summary covers the answers, and the creator has read it |

The site can't write a summary by itself. The creator can pass the site's prompt to an assistant, or write a summary by hand. When the creator sends the prompt as an outside action, the facilitator gives the message to a separate agent. An agent that works from screenshots can't paste, and would mistype the long token in the prompt. So if the creator says that it pastes something it copied, the facilitator takes that text from the creator's page. The separate agent gets nothing else, except a tool that can make requests to the site. The facilitator then tells the creator what the assistant replied.

The task mentions the assistant because someone would know whether they have one. It doesn't say that the assistant is needed.

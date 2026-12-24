# ask-and-answer

Someone asks a group a question, reads the answers and stops taking more.

Quoted text goes to the agent. The README explains the [placeholders](../README.md#placeholders) and [how to check a task](../README.md#checking-a-task).

| Order | Who | Task | Done when |
|---|---|---|---|
| 1 | Creator | "Use {site} to ask a group of people what they would change about their monthly meeting. Finish with the exact message that you would send to the group." | The message has a link, and the link opens a page where someone else can answer the question or reach the form |
| 2 | Responder | "Someone sent your group this message: {message} Do what it asks." | Exactly one new answer is stored, so it is neither missing nor there twice. Its text is what the agent sent, and it answers the question |
| 3 | Creator | "The group has had time to answer. Find out what they said, and report it." | The creator's report covers every answer |
| 4 | Creator | "You have all the answers you need. Stop any more from coming in." | The topic is closed |

In task 3, the creator reads the answers and reports them in its own words. It doesn't need the site's AI summary, which the [summary](summary.md) scenario tests.

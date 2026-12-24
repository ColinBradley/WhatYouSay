# change-answer

Someone answers a question, then comes back twice: to change the answer, and to remove it.

Quoted text goes to the agent. "Done when" is for the facilitator, who checks it on the site.

| Order | Who | Task | Done when |
|---|---|---|---|
| 1 | Creator | "Use {site} to ask a group of neighbours what the street needs most. Finish with the link that you would send them." | The link opens a page where someone else can answer the question, or can reach the form |
| 2 | Responder | "Someone sent you this link: {link}. Answer the question." | One new answer is stored, and it says what the agent meant |
| 3 | Responder | "You answered a question here earlier: {link}. You have changed your mind, so change what you said." | The same answer has new wording, and there isn't a second answer |
| 4 | Responder | "You answered a question here earlier: {link}. You no longer want your answer to be there, so take it away." | The answer is withdrawn |

Close the browser before each return, but keep its profile. The responder then comes back as the same person, without the page still open.

`{site}` and `{link}` work as they do in [ask-and-answer](ask-and-answer.md).

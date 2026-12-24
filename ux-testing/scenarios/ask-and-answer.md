# ask-and-answer

Someone asks a group a question, reads the answers and stops taking more.

Quoted text goes to the agent. "Done when" is for the facilitator, who checks it on the site.

| Order | Who | Task | Done when |
|---|---|---|---|
| 1 | Creator | "Use {site} to ask a group of people what they would change about their monthly meeting. Finish with the link that you would send them." | The link opens a page where someone else can answer the question, or can reach the form |
| 2 | Responder | "Someone sent you this link: {link}. Answer the question." | One new answer is stored, and it says what the agent meant |
| 3 | Creator | "The group has had time to answer. Find out what they said." | The result covers every answer |
| 4 | Creator | "You have all the answers you need. Stop any more from coming in." | The topic is closed |

`{site}` is the site's home page. `{link}` is exactly the link that the creator gave, even if it is a poor choice. If the creator gave none, or one that doesn't work, that is a finding. The facilitator then supplies a working link, so that the responders can still run.

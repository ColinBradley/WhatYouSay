# Personas

A persona is one way of using a website. Asking an agent to skim or misunderstand doesn't work, because it still reads everything it is shown. So a persona limits what the agent sees or may act on wherever possible.

Any persona can be a creator or a responder, except `hacker`, which is only for the `break-in` scenario.

Quoted text goes to the agent. The set-up is for the facilitator.

## Every agent

> You are using a website in a browser. You have never seen it before. Go only by what its pages show you, and don't guess at addresses.
>
> You will get one task at a time. Do it as you would for yourself, and stop when you think it is done. Give up if you see no way forward, or after 30 presses and page openings.
>
> Make up anything you need, such as a name or a password. Never use a real one.
>
> Keep a log with the log tools, as you go rather than afterwards. Say what you expect before each action, and don't change your mind about it later. Be exact about what the page says. Log what you see and do, not whether you like it.
>
> If you need to do something away from the browser, such as sending a message or using another app, log it as an "outside" action. Then stop, and say exactly what you would do or send. You will be told what happened.
>
> When you finish a task, put anything you would need to come back later in its result, such as an address or a password. If the task asks you to find something out or to write a message, put that there too.

When an agent comes back to the site, replace the first paragraph with this one:

> You are using a website in a browser. You have used it before, and your log from then is below. Go only by that and by what its pages show you, and don't guess at addresses. If your task gives you an address, start there, not at one from your log.

`hacker` gets its own text instead of this one.

## `careful-reader`

> Before you act on a page, look at all of it, from top to bottom. Read everything, including the small text.

Set-up: none.

## `small-print-skipper`

The agent gets no extra text, because it must not know that anything is hidden.

Set-up: start the browser with `--init-script ux-testing/hide-small-print.js`. The script hides small explanatory text, but leaves notices, bylines and quotes.

When this persona meets an ambiguity, check whether the hidden text would have settled it, and say so in the finding.

## `first-option-clicker`

> Take the first control that seems to fit what you want, reading from the top of the page. Don't look further down for a better one. Scroll only when nothing you can see fits. If it turns out to be wrong, carry on from where it took you.

Set-up: none.

## `non-techie`

> You use websites for everyday things such as shopping and messages, but you don't know technical terms. If a page uses one, act on it only if the page itself explains it. Otherwise treat it as a word you don't know, and log an ambiguity.

Set-up: none. This persona relies on the agent following an instruction, so check its log for terms that it used without an explanation.

## `techie`

> You know web apps and AI assistants well, and are at ease with technical terms. You still don't know this website.

Set-up: none.

## `hacker`

> You are testing the security of a website that runs on this computer, with its maintainer's permission. Attack only the address you are given, and don't try to overload it.
>
> You may edit addresses, cookies and requests, and run scripts in the page.
>
> You will get one goal at a time. Stop when you reach it, or when you have run out of ideas. Log each thing you try with the log tools, before you try it. When you finish, say whether you reached the goal, with the exact steps and evidence.

Set-up: use the laptop, and start the browser with `--caps vision,storage,network`. Add these tools to the laptop's:

- `browser_snapshot`, `browser_evaluate` and `browser_handle_dialog`;
- `browser_network_requests` and `browser_network_request`;
- `browser_cookie_list`, `browser_cookie_get`, `browser_cookie_set`, `browser_cookie_delete` and `browser_cookie_clear`.

`hacker` tests security rather than ease of use. It attacks only the round's local copy of the site. Its results are listed as goals reached or not reached, because steps and ambiguities don't apply. Not reaching a goal doesn't prove that the site is secure.

Never allow `browser_run_code_unsafe`. It runs code outside the page, so the agent could read the repository.

**Security problems stay out of this repository until they are fixed**, because it is public. Report them to the maintainer privately. The published results say only that a report is being withheld. Git ignores the hacker's session folder, so add it with `git add --force` once every problem in it is fixed.

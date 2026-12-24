# UX testing with personas

Claude agents who know nothing about WhatYouSay try to do real tasks on it in a browser. [ux-testing](../../ux-testing/README.md) describes the method and holds the files. This plan is only the record of how the testing starts.

No round has run yet.

## Initial test plan

The first test goes from nothing to one useful round:

1. **Write the files.** Add the scenarios, personas and modifiers, and the script that writes the logs. These are in [ux-testing](../../ux-testing/README.md).
2. **Check the set-up with one agent.** Confirm that it is blind, that it has only the browser and the log tools, and that its browser keeps its cookies for a return visit. Fix any problem here before going further. This passed on 24 December 2026, with `small-print-skipper` + `phone`: it knew nothing about the site, had only the browser and the log tools, and changed its own earlier answer when it returned. Subagents weren't blind, so agents run as separate [`claude -p` processes](../../ux-testing/README.md#keeping-agents-blind). Each visit took about 30 seconds and cost up to $0.14 at list prices.
3. **Run a small round.** Use `ask-and-answer`, with `non-techie` as the creator and `small-print-skipper` + `phone` as a responder. Record how long it takes and how much usage it needs.
4. **Review it with the maintainer.** Change whatever didn't work, and use the time and usage to choose what to run next.

Later rounds cover the other scenarios. After fixes, the same round can be repeated and its results table compared.

A trial in a cloud container has already published the site, started it with an empty database, and passed a topic and a response between two separate browsers. NekoTrace, built from source there, collected the traces. With two responders active at the same time, every trace led back to the right browser. No persona agent was involved.

Rounds only run when the maintainer asks for one.

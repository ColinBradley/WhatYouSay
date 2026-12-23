import { scrollBehavior, scrollPane } from './scroll-pane.js';

// This import also makes tap-to-open.js hear each click first. An item's options have then
// closed before a click on one of them measures how far to scroll.
import { quoteFor, togglesOptions } from './tap-to-open.js';

/**
 * Moves one pane of the summary split to show something the other pane points at, in either
 * direction: a citation in the tree shows the quote it was taken from, and a quote shows the
 * note it supports.
 *
 * Deliberately not an anchor. An in-page href scrolls every scrollable ancestor, so the pane
 * moved and the whole page lurched with it. Setting scrollTop on the pane alone moves only
 * what has to move; where the columns have stacked there is no scrolling pane and the page
 * scroll is the right one to use.
 *
 * A citation carries data-shows-quote, a quote carries data-shows-node, and the button that
 * stands in for a quote on a touch screen carries data-shows-quoted.
 *
 * @param {HTMLElement | null | undefined} target What to show.
 */
const show = (target) => {
    if (!target) {
        return;
    }

    // A quote of an earlier wording sits in a collapsed <details>.
    // Open it first, because a closed one has no layout to scroll to.
    for (let details = target.closest('details'); details; details = details.parentElement?.closest('details')) {
        details.open = true;
    }

    const pane = target.closest('.pane');

    if (pane && pane.scrollHeight > pane.clientHeight) {
        const offset = target.getBoundingClientRect().top
            - pane.getBoundingClientRect().top
            + pane.scrollTop;

        // A third of the way down reads as "here" without pinning it to the very edge.
        scrollPane(pane, offset - pane.clientHeight / 3);
    } else {
        target.scrollIntoView({ block: 'center', behavior: scrollBehavior() });
    }

    for (const previous of document.querySelectorAll('.is-hit')) {
        previous.classList.remove('is-hit');
    }

    target.classList.add('is-hit');
};

/** What a click asks to be shown, if anything. */
const targetOf = (event) => {
    const source = event.target.closest('[data-shows-quoted], [data-shows-quote], [data-shows-node]');

    if (!source) {
        return null;
    }

    // A quote is found by reference id rather than by element id, because one run of
    // text can answer to several references.
    if (source.dataset.showsQuote) {
        return document.querySelector(`mark[data-refs~="${source.dataset.showsQuote}"]`);
    }

    const quote = 'showsQuoted' in source.dataset ? quoteFor(source) : source;

    return document.getElementById(quote?.dataset.showsNode);
};

document.addEventListener('click', (event) => {
    if (!togglesOptions(event)) {
        show(targetOf(event));
    }
});

/**
 * The ids of the responses that a list on the page is showing, even in part.
 * One scrolled out of its pane or out of the window does not count.
 *
 * @returns {string[]}
 */
export const listedResponses = () =>
    [...document.querySelectorAll('[data-listed-response]')]
        .filter(card => {
            const box = card.getBoundingClientRect();
            const pane = card.closest('.pane')?.getBoundingClientRect();

            return box.bottom > Math.max(0, pane?.top ?? 0)
                && box.top < Math.min(window.innerHeight, pane?.bottom ?? Infinity);
        })
        .map(card => card.dataset.listedResponse);

/**
 * Opens a .tap-to-open item's options when it is tapped on a touch screen, and closes them on
 * another tap or once an option is chosen. app.css hides the options until then.
 */

const isTouch = matchMedia('(hover: none)');

/** The quote under the last tap that opened or closed a response, if there was one. */
let tappedQuote = null;

/**
 * Opens one item's options and closes any others.
 *
 * @param {Element | null} item The .tap-to-open item, or null to close them all.
 */
const openOptions = (item) => {
    for (const open of document.querySelectorAll('.tap-to-open.is-open')) {
        open.classList.remove('is-open');
    }

    item?.classList.add('is-open');

    // Opening and closing moves what is below. The pane then has to remember its place
    // again, otherwise the next live update would scroll it by that much.
    for (const pane of document.querySelectorAll('.pane')) {
        pane.dispatchEvent(new Event('scroll'));
    }
};

/** The item that a click is inside, on a touch screen. */
const itemAt = (event) =>
    isTouch.matches ? event.target.closest('.tap-to-open') : null;

/**
 * Whether a click opens or closes an item's options.
 * Such a click does nothing else, even when it lands on a quote.
 *
 * @param {MouseEvent} event The click.
 */
export const togglesOptions = (event) =>
    itemAt(event) !== null && !event.target.closest('a, button, summary');

/**
 * The quote that an option in an item is about. A response can be quoted in several places,
 * so the quote that was tapped to open the options wins. Otherwise it is the item's first quote.
 *
 * @param {Element} option The option that was chosen.
 * @returns {HTMLElement | null}
 */
export const quoteFor = (option) => {
    const item = option.closest('.tap-to-open');

    return item?.contains(tappedQuote) ? tappedQuote : item?.querySelector('[data-shows-node]');
};

document.addEventListener('click', (event) => {
    const item = itemAt(event);

    if (togglesOptions(event)) {
        tappedQuote = event.target.closest('[data-shows-node]');
        openOptions(item.classList.contains('is-open') ? null : item);
    } else if (item && event.target.closest('.on-demand, .node-actions')) {
        // Choosing an option is the end of it.
        openOptions(null);
    }
});

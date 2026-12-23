/** The scroll behaviour: smooth, unless the viewer has asked for less motion. */
export const scrollBehavior = () =>
    matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth';

/**
 * Scrolls a pane to a block offset.
 *
 * @param {HTMLElement} pane The scrolling pane.
 * @param {number} wanted The offset from the pane's block start, in pixels.
 */
export const scrollPane = (pane, wanted) => {
    const before = pane.scrollTop;

    pane.scrollTo({ top: wanted, behavior: scrollBehavior() });

    // A smooth scroll can be accepted and then never performed, which loses the
    // movement the click was for rather than degrading to a jump. A timer rather
    // than requestAnimationFrame, because a hidden tab runs one and not the other.
    setTimeout(() => {
        if (pane.scrollTop === before && Math.round(wanted) !== Math.round(before)) {
            pane.scrollTo({ top: wanted, behavior: 'auto' });
        }
    }, 300);
};

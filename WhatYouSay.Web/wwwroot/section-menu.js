/**
 * <section-menu> marks which of its links leads to the section being read, with aria-current.
 * Each link's fragment names the section's element. The links still work without JavaScript.
 */
customElements.define('section-menu', class SectionMenu extends HTMLElement {
    #update = () => this.#markCurrent();

    // The address changes after the click event, so wait for the click to finish.
    #updateAfterClick = () => setTimeout(this.#update);

    connectedCallback() {
        addEventListener('scroll', this.#update, { passive: true });

        // Following a link doesn't always scroll the page, such as when the page is already at its end.
        addEventListener('popstate', this.#update);
        this.addEventListener('click', this.#updateAfterClick);
        addEventListener('resize', this.#update);

        // The sections may not be on the page yet. Blazor adds the menu before them when the page becomes
        // interactive, and measuring the page while it is that short would scroll it to the top.
        requestAnimationFrame(this.#update);
    }

    disconnectedCallback() {
        removeEventListener('scroll', this.#update);
        removeEventListener('popstate', this.#update);
        this.removeEventListener('click', this.#updateAfterClick);
        removeEventListener('resize', this.#update);
    }

    #markCurrent() {
        const items = [...this.querySelectorAll('a')]
            .map(link => ({ link, section: document.getElementById(link.hash.slice(1)) }))
            .filter(item => item.section);
        const furthest = document.documentElement.scrollHeight - innerHeight;

        // The last sections may be too short to reach the top of the window. So the line that a
        // section must pass to be current moves from the top of the window to the bottom as the
        // page scrolls.
        const line = furthest > 0 ? innerHeight * scrollY / furthest : 0;

        // Straight after following a link, the section it names is current wherever the line is.
        const current = items.find(item => item.link.hash === location.hash && this.#isWhereLinkLeads(item.section, furthest))
            ?? items.findLast(item => item.section.getBoundingClientRect().top <= line)
            ?? items[0];

        for (const { link } of items) {
            if (link === current.link) {
                link.setAttribute('aria-current', 'true');
            } else {
                link.removeAttribute('aria-current');
            }
        }
    }

    /** Whether the page is scrolled to where following a link to the section leaves it. */
    #isWhereLinkLeads(section, furthest) {
        const wanted = scrollY + section.getBoundingClientRect().top - parseFloat(getComputedStyle(section).scrollMarginTop);

        return Math.abs(Math.min(wanted, furthest) - scrollY) < 2;
    }
});

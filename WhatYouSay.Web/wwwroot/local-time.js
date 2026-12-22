/**
 * <local-time datetime="…"> shows a moment in the reader's time zone, which the server doesn't
 * know. A time from today shows without its date.
 *
 * The text goes in a shadow root, so the element's own content only shows without JavaScript.
 *
 * App.razor loads this in the page's head, before any content. The browser then never draws an
 * element before it is defined, so the reader never sees the server's UTC text.
 */
customElements.define('local-time', class LocalTime extends HTMLElement {
    static observedAttributes = ['datetime'];

    // The site is in English, so the month's name is too, whatever the browser's language.
    static #format = new Intl.DateTimeFormat('en-US', {
        day: 'numeric',
        month: 'short',
        year: 'numeric',
        hour: '2-digit',
        minute: '2-digit',
        hourCycle: 'h23',
    });

    /** Every element on the page. */
    static #onPage = new Set();

    static {
        // A time from today needs its date once the day has changed.
        setInterval(() => LocalTime.#onPage.forEach(element => element.#show()), 60_000);
    }

    #time = document.createElement('time');

    constructor() {
        super();
        this.attachShadow({ mode: 'open' }).append(this.#time);
    }

    connectedCallback() {
        LocalTime.#onPage.add(this);
    }

    disconnectedCallback() {
        LocalTime.#onPage.delete(this);
    }

    attributeChangedCallback() {
        this.#show();
    }

    #show() {
        const at = new Date(this.getAttribute('datetime'));
        const parts = Object.fromEntries(
            LocalTime.#format.formatToParts(at).map(part => [part.type, part.value]));
        const time = `${parts.hour}:${parts.minute}`;

        this.#time.dateTime = this.getAttribute('datetime');
        this.#time.textContent = at.toDateString() === new Date().toDateString()
            ? time
            : `${parts.day} ${parts.month} ${parts.year} ${time}`;
    }
});

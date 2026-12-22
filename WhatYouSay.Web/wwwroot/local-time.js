/**
 * <local-time datetime="…"> shows a moment in the reader's time zone and regional format.
 * The server doesn't know the time zone. A time from today shows without its date.
 *
 * The text goes in a shadow root, so the element's own content only shows without JavaScript.
 *
 * App.razor loads this in the page's head, before any content. The browser then never draws an
 * element before it is defined, so the reader never sees the server's UTC text.
 */
customElements.define('local-time', class LocalTime extends HTMLElement {
    static observedAttributes = ['datetime'];

    static #dateAndTime = new Intl.DateTimeFormat(navigator.languages, { dateStyle: 'medium', timeStyle: 'short' });

    static #timeOnly = new Intl.DateTimeFormat(navigator.languages, { timeStyle: 'short' });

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
        const isToday = at.toDateString() === new Date().toDateString();
        const format = isToday ? LocalTime.#timeOnly : LocalTime.#dateAndTime;

        this.#time.dateTime = this.getAttribute('datetime');

        // Tells a screen reader how to say the month, because the rest of the page is in English.
        this.#time.lang = format.resolvedOptions().locale;
        this.#time.textContent = format.format(at);
    }
});

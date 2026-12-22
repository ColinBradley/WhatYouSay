/**
 * Rewrites each <time> in the reader's time zone, which the server doesn't know.
 * A time from today shows without its date.
 *
 * App.razor loads this in the page's head, before any content. The observer then rewrites each
 * time before the browser draws it, so the reader never sees the server's UTC text.
 */
(() => {
    // The site is in English, so the month's name is too, whatever the browser's language.
    const format = new Intl.DateTimeFormat('en-US', {
        day: 'numeric',
        month: 'short',
        year: 'numeric',
        hour: '2-digit',
        minute: '2-digit',
        hourCycle: 'h23',
    });

    const textFor = (at) => {
        const parts = Object.fromEntries(format.formatToParts(at).map(part => [part.type, part.value]));
        const time = `${parts.hour}:${parts.minute}`;

        return at.toDateString() === new Date().toDateString()
            ? time
            : `${parts.day} ${parts.month} ${parts.year} ${time}`;
    };

    const localise = (element) => {
        const text = element.firstChild;

        if (!(text instanceof Text)) {
            return;
        }

        const wanted = textFor(new Date(element.dateTime));

        // Change the text node's data instead of replacing the node, because Blazor updates the
        // node it created. Writing even the same data would call the observer below without end.
        if (text.data !== wanted) {
            text.data = wanted;
        }
    };

    // Covers the page as it loads, live updates and page navigation.
    // The last two can also put an existing time back to UTC.
    new MutationObserver((records) => {
        for (const record of records) {
            for (const node of record.type === 'childList' ? record.addedNodes : [record.target]) {
                const element = node instanceof Element ? node : node.parentElement;
                const around = element?.closest('time');

                if (around) {
                    localise(around);
                } else if (node instanceof Element) {
                    node.querySelectorAll('time').forEach(localise);
                }
            }
        }
    }).observe(document, {
        childList: true,
        subtree: true,
        characterData: true,
        attributeFilter: ['datetime'],
    });

    // A time from today needs its date once the day has changed.
    setInterval(() => document.querySelectorAll('time').forEach(localise), 60_000);
})();

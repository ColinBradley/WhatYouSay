/**
 * Listens for text selected in the response pane, and offers to quote it on the picked point.
 * Also makes Enter leave a point's text box, which saves it.
 *
 * The selected string is sent as it reads. The pane renders each body as plain text, and its
 * existing quotes as <mark> around that text, so a selection is a substring of what is stored.
 * The server checks anyway.
 *
 * @param {any} editor The .NET SummaryEditor.
 * @returns {{ stop: () => void }} Call stop once the editor has gone from the page.
 */
export function listen(editor) {
    const stopping = new AbortController();
    const { signal } = stopping;

    const button = document.createElement('button');

    button.type = 'button';
    button.className = 'primary quote-selection';
    button.textContent = 'Quote this';
    button.hidden = true;
    document.body.append(button);

    let pending = null;
    let settling = 0;

    const hide = () => {
        pending = null;
        button.hidden = true;
    };

    // Keeps the button under the selected text, and out of sight while that is scrolled away.
    const place = () => {
        const box = pending.range.getBoundingClientRect();
        const pane = pending.pane.getBoundingClientRect();

        button.hidden = box.bottom < pane.top || box.bottom > pane.bottom;
        button.style.top = `${box.bottom + window.scrollY + 6}px`;
        button.style.left = `${Math.max(8, box.left + window.scrollX)}px`;
    };

    const offer = () => {
        const selection = window.getSelection();

        if (!selection || selection.isCollapsed) {
            hide();

            return;
        }

        const body = selection.anchorNode?.parentElement?.closest('[data-response]');

        // Both ends inside one body, or the string spans things that are not the response.
        if (!body || body !== selection.focusNode?.parentElement?.closest('[data-response]')) {
            hide();

            return;
        }

        const quote = selection.toString();

        if (quote.trim().length === 0) {
            hide();

            return;
        }

        pending = {
            response: body.dataset.response,
            quote,
            range: selection.getRangeAt(0),
            pane: body.closest('.pane'),
        };
        place();
    };

    // mouseup rather than selectionchange: the latter fires per character while dragging,
    // and the button would chase the cursor across the pane.
    document.addEventListener('mouseup', offer, { signal });

    // Selecting by touch ends without a mouseup, so wait for the selection to settle.
    // The wait also lets a tap on the button arrive before the selection it clears is noticed.
    document.addEventListener('selectionchange', () => {
        if (matchMedia('(hover: none)').matches) {
            clearTimeout(settling);
            settling = setTimeout(offer, 300);
        }
    }, { signal });

    document.addEventListener('scroll', () => pending && place(), { capture: true, passive: true, signal });

    button.addEventListener('click', async () => {
        if (!pending) {
            return;
        }

        const { response, quote } = pending;

        hide();
        window.getSelection()?.removeAllRanges();

        await editor.invokeMethodAsync('QuoteSelectionAsync', response, quote);
    });

    document.addEventListener('keydown', (event) => {
        if (event.key === 'Escape') {
            hide();
        }

        // A point is one line of text, so Enter does what it does in an input.
        if (event.key === 'Enter' && !event.isComposing && event.target.matches('.tree textarea')) {
            event.preventDefault();
            event.target.blur();
        }
    }, { signal });

    return {
        stop: () => {
            stopping.abort();
            clearTimeout(settling);
            button.remove();
        },
    };
}

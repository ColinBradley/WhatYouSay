/**
 * Asks before leaving a page while a form holds unsaved work, which is when either:
 * - It is marked data-guards-work, and a field differs from what the server sent.
 * - It is marked data-unsaved. An interactive form is while it differs from what is stored, and a
 *   static form is when the server sends back values that it refused to save.
 */

const question = 'Leave this page? Changes you made will not be saved.';

/** Whether the page is about to unload for something that needs no more asking. */
let isLeaving = false;

/** @param {HTMLFormElement} [except] A form whose own work is about to be saved. */
function hasUnsavedWork(except) {
    return [...document.querySelectorAll('form[data-guards-work], form[data-unsaved]')]
        .some(form => form !== except && (form.hasAttribute('data-unsaved') || [...form.elements].some(isChanged)));
}

function isChanged(field) {
    if (field.disabled || field.type === 'hidden') {
        return false;
    }

    if (field.type === 'checkbox' || field.type === 'radio') {
        return field.checked !== field.defaultChecked;
    }

    // A text box's value always has plain line feeds, but stored text may have the line endings that a form posts.
    return field.matches('input, textarea') && field.value !== field.defaultValue.replace(/\r\n?/g, '\n');
}

// Only covers a reload, closing the tab and leaving the site by its address.
// Everything else asks below, because iOS never shows this question.
addEventListener('beforeunload', (event) => {
    if (!isLeaving && hasUnsavedWork()) {
        event.preventDefault();
    }

    // The page stays if the server answers with a download.
    isLeaving = false;
});

document.addEventListener('submit', (event) => {
    // An interactive form saves without leaving the page. Once disconnected, nothing handles it,
    // so the browser would load the page again without saving.
    if (event.target.method !== 'post') {
        if (isDisconnected()) {
            event.preventDefault();
        }

        return;
    }

    if (hasUnsavedWork(event.target) && !confirm(question)) {
        event.preventDefault();
    } else {
        isLeaving = true;
    }
});

// Capturing asks before Blazor follows the link by fetching the next page.
document.addEventListener('click', (event) => {
    const link = event.target.closest('a[href]');

    if (!link || opensElsewhere(event, link) || isWithinPage(link.href) || !hasUnsavedWork()) {
        return;
    }

    if (!confirm(question)) {
        event.preventDefault();
        event.stopPropagation();

        return;
    }

    // Blazor would keep the page's elements, and what was typed in them, where the next page has the same ones.
    // Opting the link out makes the browser load the next page instead.
    isLeaving = true;
    link.setAttribute('data-enhance-nav', 'false');
}, { capture: true });

// Going back to a page that Blazor fetched never raises beforeunload.
// A browser without the Navigation API goes back without asking.
window.navigation?.addEventListener('navigate', (event) => {
    if (event.navigationType === 'traverse'
        && event.cancelable
        && event.destination.sameDocument
        && !differsBySection(event.destination.url)
        && hasUnsavedWork()) {
        if (confirm(question)) {
            // A disconnected page loads the next one in full, which would ask again.
            isLeaving = isDisconnected();
        } else {
            event.preventDefault();
        }
    }
});

/** Whether the page has lost its connection for good. ReconnectModal marks it. */
function isDisconnected() {
    return document.body.hasAttribute('data-disconnected');
}

function opensElsewhere(event, link) {
    return event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey
        || link.hasAttribute('download') || (link.target && link.target !== '_self');
}

/** Whether following a link to the address stays on the page. Without a fragment, Blazor loads the page again. */
function isWithinPage(address) {
    return new URL(address).hash !== '' && isSamePage(address);
}

/** Whether going back to the address only moves to another section, which keeps what was typed. */
function differsBySection(address) {
    return new URL(address).hash !== location.hash && isSamePage(address);
}

function isSamePage(address) {
    const url = new URL(address);

    return url.origin === location.origin && url.pathname === location.pathname && url.search === location.search;
}

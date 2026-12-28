/**
 * Asks before leaving a page while a form marked data-guards-work holds unsaved work.
 *
 * A form holds unsaved work when a field differs from what the server sent. Add data-unsaved when
 * the server sends back values that it refused to save.
 */

/** The form being submitted, whose own work is about to be saved. */
let submitting = null;

function hasUnsavedWork() {
    return [...document.querySelectorAll('form[data-guards-work]')]
        .some(form => form !== submitting && (form.hasAttribute('data-unsaved') || [...form.elements].some(isChanged)));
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

document.addEventListener('submit', event => submitting = event.target);

addEventListener('beforeunload', (event) => {
    if (hasUnsavedWork()) {
        event.preventDefault();
    }

    // The person may choose to stay, and then edit the form again.
    submitting = null;
});

// Blazor follows links by fetching the next page, which never raises beforeunload.
// Opting the link out makes the browser follow it instead. Capturing runs this before Blazor.
document.addEventListener('click', (event) => {
    const link = event.target.closest('a[href]');

    if (link && !link.hasAttribute('data-enhance-nav') && !isSamePage(link.href) && hasUnsavedWork()) {
        link.setAttribute('data-enhance-nav', 'false');
        setTimeout(() => link.removeAttribute('data-enhance-nav'));
    }
}, { capture: true });

// Going back to a page that Blazor fetched never raises beforeunload either.
// A browser without the Navigation API goes back without asking.
window.navigation?.addEventListener('navigate', (event) => {
    if (event.navigationType === 'traverse'
        && event.cancelable
        && event.destination.sameDocument
        && !isSamePage(event.destination.url)
        && hasUnsavedWork()
        && !confirm('Leave this page? Changes you made may not be saved.')) {
        event.preventDefault();
    }
});

/** Whether the address differs from the current one by its fragment at most. */
function isSamePage(address) {
    const url = new URL(address);

    return url.origin === location.origin && url.pathname === location.pathname && url.search === location.search;
}

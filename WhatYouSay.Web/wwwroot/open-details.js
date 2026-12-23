/**
 * A button with data-opens opens the <details> with that id, and focuses the text box in it.
 */
document.addEventListener('click', (event) => {
    const opener = event.target.closest('[data-opens]');
    const details = opener && document.getElementById(opener.dataset.opens);

    if (details) {
        details.open = true;
        details.querySelector('textarea')?.focus();
    }
});

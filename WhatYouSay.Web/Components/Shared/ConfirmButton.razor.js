/**
 * Opens and closes a ConfirmButton's question in a browser that doesn't support command and
 * commandfor. Without this, pressing the button there would do nothing.
 */
if (!('command' in HTMLButtonElement.prototype)) {
    document.addEventListener('click', (event) => {
        const button = event.target.closest('button[commandfor]');

        if (!button) {
            return;
        }

        const dialog = document.getElementById(button.getAttribute('commandfor'));

        if (button.getAttribute('command') === 'show-modal') {
            dialog.showModal();
        } else {
            dialog.close();
        }
    });
}

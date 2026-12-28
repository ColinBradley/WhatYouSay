/**
 * <toast-message> is shown and hidden by its styles. This script announces it to screen readers.
 */
customElements.define('toast-message', class ToastMessage extends HTMLElement {
    connectedCallback() {
        // Screen readers announce a change to a status, but not the text that a page loads with.
        const notice = this.firstElementChild;

        notice.hidden = true;
        setTimeout(() => notice.hidden = false, 100);
    }
});

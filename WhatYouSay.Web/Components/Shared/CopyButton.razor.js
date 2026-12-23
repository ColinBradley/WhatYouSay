/**
 * <copy-button source="…"> copies the text field with that id when the button inside it is
 * pressed. The button then reads "Copied" for two seconds.
 */
customElements.define('copy-button', class CopyButton extends HTMLElement {
    /** The button's own text, while it says "Copied". */
    #label = null;

    #timer = 0;

    connectedCallback() {
        this.addEventListener('click', this.#copy);
    }

    async #copy() {
        const field = document.getElementById(this.getAttribute('source'));

        try {
            await navigator.clipboard.writeText(field.value);
        } catch {
            // Needs a secure context, which plain http on a LAN is not. Select it instead so
            // the keyboard still works.
            field.select();

            return;
        }

        const button = this.querySelector('button');

        this.#label ??= button.textContent;
        button.textContent = 'Copied';

        clearTimeout(this.#timer);
        this.#timer = setTimeout(() => {
            button.textContent = this.#label;
            this.#label = null;
        }, 2000);
    }
});

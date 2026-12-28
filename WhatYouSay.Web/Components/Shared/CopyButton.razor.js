/**
 * <copy-button source="…"> copies the text field or the link's address with that id when the
 * button inside it is pressed. The button then says "Copied" for two seconds, in its text or,
 * when it is only an icon, in its tooltip and accessible name. The copied attribute is set for
 * the same two seconds, so that the icon can change.
 */
customElements.define('copy-button', class CopyButton extends HTMLElement {
    /** The button's own label, while it says "Copied". */
    #label = null;

    #timer = 0;

    connectedCallback() {
        this.addEventListener('click', this.#copy);
    }

    async #copy() {
        const source = document.getElementById(this.getAttribute('source'));
        const isLink = source instanceof HTMLAnchorElement;

        try {
            await navigator.clipboard.writeText(isLink ? source.href : source.value);
        } catch {
            // Needs a secure context, which plain http on a LAN is not. Select it instead so
            // the keyboard still works.
            if (isLink) {
                getSelection().selectAllChildren(source);
            } else {
                source.select();
            }

            return;
        }

        const button = this.querySelector('button');

        this.#label ??= button.ariaLabel ?? button.textContent;
        this.#show(button, 'Copied');
        this.toggleAttribute('copied', true);

        clearTimeout(this.#timer);
        this.#timer = setTimeout(() => {
            this.#show(button, this.#label);
            this.#label = null;
            this.toggleAttribute('copied', false);
        }, 2000);
    }

    #show(button, label) {
        if (button.ariaLabel === null) {
            button.textContent = label;
        } else {
            button.ariaLabel = label;
            button.title = label;
        }
    }
});

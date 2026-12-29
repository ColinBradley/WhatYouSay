// Set up event handlers
const reconnectModal = document.getElementById("components-reconnect-modal");
reconnectModal.addEventListener("components-reconnect-state-changed", handleReconnectStateChanged);

const retryButton = document.getElementById("components-reconnect-button");
retryButton.addEventListener("click", retry);

const resumeButton = document.getElementById("components-resume-button");
resumeButton.addEventListener("click", resume);

const updatesStopped = document.getElementById("updates-stopped");
updatesStopped.querySelector("button").addEventListener("click", () => location.reload());

function handleReconnectStateChanged(event) {
    if (event.detail.state === "show") {
        reconnectModal.showModal();
    } else if (event.detail.state === "hide") {
        reconnectModal.close();
    } else if (event.detail.state === "failed") {
        document.addEventListener("visibilitychange", retryWhenDocumentBecomesVisible);
    } else if (event.detail.state === "rejected") {
        reload();
    }
}

async function retry() {
    document.removeEventListener("visibilitychange", retryWhenDocumentBecomesVisible);

    try {
        // Reconnect will asynchronously return:
        // - true to mean success
        // - false to mean we reached the server, but it rejected the connection (e.g., unknown circuit ID)
        // - exception to mean we didn't reach the server (this can be sync or async)
        const successful = await Blazor.reconnect();
        if (!successful) {
            // We have been able to reach the server, but the circuit is no longer available.
            // We'll reload the page so the user can continue using the app as quickly as possible.
            const resumeSuccessful = await Blazor.resumeCircuit();
            if (!resumeSuccessful) {
                reload();
            } else {
                reconnectModal.close();
            }
        }
    } catch (err) {
        // We got an exception, server is currently unavailable
        document.addEventListener("visibilitychange", retryWhenDocumentBecomesVisible);
    }
}

async function resume() {
    try {
        const successful = await Blazor.resumeCircuit();
        if (!successful) {
            reload();
        }
    } catch {
        reconnectModal.classList.replace("components-reconnect-paused", "components-reconnect-resume-failed");
    }
}

async function retryWhenDocumentBecomesVisible() {
    if (document.visibilityState === "visible") {
        await retry();
    }
}

// Closes the dialog first, because someone with unsaved work may choose to stay on the page.
function reload() {
    reconnectModal.close();
    reconnectModal.removeAttribute("class");
    loadPagesInFull();

    addEventListener("beforeunload", (event) => {
        if (event.defaultPrevented) {
            // Still running a moment later means that they stayed. The page can't reconnect any more.
            setTimeout(() => updatesStopped.hidden = false, 500);
        }
    }, { once: true });

    location.reload();
}

// Blazor changes pages without a full load, so nothing interactive on the next one would start either.
function loadPagesInFull() {
    const { pathname, search } = location;

    document.body.setAttribute("data-disconnected", "");
    document.body.setAttribute("data-enhance-nav", "false");

    addEventListener("popstate", () => {
        if (location.pathname !== pathname || location.search !== search) {
            location.reload();
        }
    });
}

// Hides the site's small explanatory text, for the small-print-skipper persona.
// Pass it to the persona's browser with Playwright MCP's --init-script option.
//
// Bylines, quotes, notices and groups of controls are small too, but they aren't explanations, so
// they stay. An adopted style sheet outlasts Blazor's page updates, which can remove a <style>
// element that the server didn't send.

const sheet = new CSSStyleSheet();

sheet.replaceSync(`
    .fine:not(.controls, .details, .citations, .verbatim, .notice, blockquote, summary) {
        display: none !important;
    }
`);

document.adoptedStyleSheets = [...document.adoptedStyleSheets, sheet];

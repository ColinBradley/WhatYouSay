// Hides the site's small explanatory text, for the small-print-skipper persona.
// Pass it to the persona's browser with Playwright MCP's --init-script option.
//
// Bylines, quotes, notices, times and groups of controls are small too, but they aren't
// explanations, so they stay. Text with a link or another control in it also stays, because hiding
// it would take away a route that someone could use.
//
// An adopted style sheet outlasts Blazor's page updates, which can remove a <style>
// element that the server didn't send.

const sheet = new CSSStyleSheet();

sheet.replaceSync(`
    .fine:not(.controls, .details, .citations, .verbatim, .notice, blockquote, summary, :has(a, button, input, local-time)) {
        display: none !important;
    }
`);

document.adoptedStyleSheets = [...document.adoptedStyleSheets, sheet];

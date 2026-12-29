# WhatYouSay.Web

Blazor Server front end and the summariser REST API. General rules are in the root [AGENTS.md](../AGENTS.md).

## UI

- **Disable, don't hide.** A control someone cannot use stays on the page, disabled, with a `title` on the control itself saying why. Hiding it leaves people wondering whether the feature exists.
- **The exception is a dense set of repeated controls**, where one control per item across a long list buries the content it acts on. Those get `.on-demand` inside a `.hoverable`, which reveals on hover *and* on focus-within, and unconditionally where hover does not exist. Add `.tap-to-open` where a list would still be too busy on a touch screen: a tap on the item then opens its controls, so put a `.touch-only` tip above the list to say so. Hidden means transparent or clipped, never `display: none` — a removed control leaves the tab order, and then focus-within can never fire to reveal it. Cancel its size with position or a negative margin instead, so hiding still costs no space. `.hoverable` wraps the item's own head and never its children or its comment box, or crossing the gap between two children lights the parent up and a caret in a box holds it open. Anything the group produced — a reaction count above zero — is data rather than a control, and stays visible.
- **Ask before deleting something permanently.** Use `ConfirmButton`, which works for a form post and in an interactive component.
- **Confirm a save with a `Toast`.** An outcome the reader must read or act on goes in a notice on the page instead.
- **Ask before unsaved work is lost.** Put `data-guards-work` on a static form that people type into, and `data-unsaved` on it when it comes back with values that were refused. On an interactive form, set `data-unsaved` while it differs from what is stored.
- **A link opens another page, and a button does something.** Never make a link look like a button. Put a row of links in `.controls.links`.
- **Label a field, and give it no placeholder.** An example suggests what kind of topic the site is for, and it is for any kind.
- **Show who wrote something with `Byline`, and a date or time with `LocalTime`.** The server doesn't know the reader's time zone, so never format a date for the page yourself. `AuthorName` is for a name inside a sentence or a list.
- **JavaScript goes in a module that exports its functions**, one per feature. Put a component's own script beside it, in its `.razor.js`, and import it from the component. One that has to work before a circuit starts, or on a static page, is loaded by `App.razor` instead.
- **Each page has a folder in `Components/Pages`, named after the page.** A component that only one page uses goes in the folder of that page. `Components/Shared` is for components that several pages use, and for general ones such as `Toast`.
- Component code lives in a `.razor.cs` partial class, not an `@code` block. Only leave code inline when it is a line or two.
- In a component, properties come first, then the lifecycle methods in the order they run, starting with `OnInitializedAsync` and ending with disposal. Everything else follows, with related methods together.
- Static SSR and form posts by default. `InteractiveServer` when refreshing the page is a bad idea, and for anything only an admin uses. Admin pages may require JavaScript.

## Interactive components

An interactive component sits inside a static shell, because a circuit has no response to set headers on: anything cookie- or auth-shaped happens in the shell before the circuit starts.

- Parameters are ids and primitives, never entities. The component loads its own data.
- Open a DI scope per operation. A scoped `DbContext` otherwise lives as long as the circuit and answers later reads from what it first tracked.
- Reaching a parent through a cascaded value is an ordinary method call the framework never sees, so the parent needs an explicit `StateHasChanged` or its own rendering will not move.
- `TopicLiveUpdates` tells every circuit showing a topic that something on it changed, and each one reloads what its viewer may see. Every web write path publishes once its change is committed, including admin pages and the summariser API. A refused write publishes nothing. A new write path publishes too.
- A write publishes rather than refreshing itself, so the writer's screen updates by the same path as everyone else's.
- A live view subscribes before its first load, drops a load that a later one overtook, reloads on `CircuitReconnection`, and unsubscribes on disposal. `TopicFeed` does all of that for the reader panes.

## CSS

No framework. `wwwroot/app.css` holds role-named tokens (`--control-padding`, `--panel-gap`), a small set of composable classes that read them, and base element styles. A component composes by overriding a token in its own scope, never by inventing a size.

- **A parent spaces its children.** `gap` on the container, never `margin` on the child to push the next one away — the only margins left are `margin: 0` resets and `margin-inline-start: auto`, which is alignment rather than spacing.
- Directions are logical (`inline-start`, `block-end`), never left, right, top or bottom, so a page mirrors under `dir="rtl"`. Markup order is reading order: put what comes first in the DOM first rather than reordering it visually.
- **A page is a `.page` that starts with a `PageHeader`.** Only the presentation page lays itself out. The page's grid centres the content and lets the header's band span the window. Add `.narrow` for a form or a single column of reading, or `.fills-window` for a page that is only a title band and a `.split`, so that just the panes scroll. Those are the only two page widths, so never set one inline.
- Put a heading and its content in one `.stack`, and let the page or a `.panel.divided` space the stacks. A heading then sits closer to its own content than to the section above it.
- Redefining a token on a page wrapper inherits it into every nested scope. Where only the page's own rhythm is meant, set `gap` directly, as `.page` does.
- Sizes are `em`, so a scope that sets `font-size` rescales everything inside it. Set `font-size` only at deliberate anchors — never on a container that can contain itself, or it compounds through the recursion.
- **Text is never wider than `--prose-measure`.** `app.css` caps paragraphs, quotes and notices, so a page needs no width of its own for them.
- Hairlines are `px`; a fractional `em` border rounds away at some zoom levels.
- An author `display` outranks the user agent's `[hidden]` rule, so `app.css` forces it. Without that, `element.hidden = true` does nothing to anything styled here.
- Light and dark come from `light-dark()` against `color-scheme: light dark`. One declaration per token, no media query, no second block.
- **A component's own styles go beside it, in its `.razor.css`.** The global sheet is for tokens, base element styles, and classes that several components use. Try the shared classes first, because a component often needs no styles of its own. Scoped CSS can't reach into a child component without `::deep`, so give the child a parameter instead. The exception is a parent that lays out its child components, as `PresentReader` does.
- `App.razor` sets `<base href="/">`, so a bare `#fragment` href resolves against the base URL and navigates away.

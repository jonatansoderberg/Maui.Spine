# Issue #918 — Attribute titles resolve through the string store

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/918
**Branch:** issue/918-localized-attribute-titles
**Status:** Completed

## Plan

Found in the out-of-the-box review of 2026-12-09: every app with two languages carries a workaround for a page
title, because the attribute's literal overwrites the title the view model took from the string store (AI:Dash
Connect and HOME:Dash Connect set it again in a `PropertyChanged` handler; Glukos and Orientera leave the
attribute's title empty and set theirs again on the main thread after `OnAppearingAsync`). The docs described the
workaround (`macos-options.md`) instead of a fix.

`SpineShortcut.Title` already takes a key in the string store. Do the same for the other texts an attribute holds:

1. `Title` of the `Navigable…` attributes, `TabTitle`, the text of `[PageAction]`, `Title` and `Description` of
   `[Searchable]`.
2. A text that is not a key stays as written.
3. An attribute without a title leaves the view model's own title alone.
4. A culture change gives the new text, unless the page has replaced the title since.

## Changes

- `Services/KeyedText.cs` (new, internal, no MAUI types): `Lookup(text)` gives the store's text for a key and the
  text itself otherwise; an instance remembers the key and what it gave, and `TryRefresh` gives the new text after a
  culture change when the current one is still the key's.
- `NavigableMeta.Apply`: the title goes through `KeyedText`; an empty attribute title no longer clears the view
  model's `Title`; the page's view is tracked once (`SpineTheme.Track`), so a culture change refreshes the title and
  the declared actions.
- `PageActionDiscovery`: a declared action's text goes through `KeyedText`; `PageAction.RefreshKeyedText` follows
  the culture, and the description with it when it was the text.
- `SpineTabbedHostPage`: tab titles are looked up when the bar is built and again on a culture change.
- `SearchIndex`: a searchable page's title and description are looked up when the index is synchronised.
- `SpineShortcut.DisplayTitle` uses the same lookup.
- Tests: `KeyedTextTests` (five cases) in `Plugin.Maui.Spine.Core.Tests`.
- Showcase: the Strings page's own title is a key (`Strings.Title`), with an example that says so.
- Docs: `strings.md` (new section "Titles in attributes"), `settings-pages.md`, `macos-options.md` (the workaround
  is no longer needed), `tab-host.md`, `page-actions.md`.

## Decisions

- **A key is recognised by being in the store, not by a marker.** `SpineShortcut.Title` already works this way, an
  app in one language keeps its literal titles untouched, and a text with a space in it can never be a key by
  accident. No `TitleKey` property beside `Title`: two properties for one text would be one more thing to choose
  between.
- **An empty attribute title means "the page names itself".** Before, it cleared the view model's title, which is
  what Glukos and Orientera worked around. A page with a fixed title still gets it applied every time, as before,
  so a page that shows a document's name and falls back to the attribute's behaves as it did.
- **A refresh never overwrites a title the page has set since.** `KeyedText` compares with what it gave last.
- **The search index is not rebuilt on a culture change.** It is synchronised at start as before; Spotlight shows
  the language of the last start.
- Not verified on a device: built for `net10.0-ios` and unit-tested; the Showcase's Strings page shows the title
  following the language switch and should be looked at once on a phone.

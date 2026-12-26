# Building and Using `FindInText`: Zero-JavaScript In-Note Search for Blazor

When a Blazor application displays long-form plain text—an incident report in a bug journal, a postmortem, or a research note in a knowledge base—users quickly need a way to locate specific phrases. Relying on the browser's built-in `Ctrl+F` searches the entire page, including navigation and surrounding UI, and gives your application no awareness of match counts or context.

`FindInText` is a lightweight, self-contained Blazor component built for .NET 11 that adds scoped, accessible in-note search with minimal setup. It requires **no custom JavaScript, no third-party NuGet packages, no manual event listeners, and no disposal logic**.

---

## Drop-In Simplicity

Using `FindInText` on any interactive Blazor page takes a single component tag and three straightforward parameters:

```razor
@rendermode InteractiveServer

<FindInText Label="incident report"
            Text="@_report"
            MatchCountChanged="CountChanged" />

@code {
    private string _report =
        "A null reference occurred during import.\n" +
        "The retry also failed with a NULL reference.\n" +
        "We added validation before processing.";

    private int _matchCount;

    private void CountChanged(int count) => _matchCount = count;
}
```

That is the entire integration surface:

| Parameter | Type | Purpose |
| :--- | :--- | :--- |
| `Label` | `string` | Identifies the note for both the search field's `<label>` (`Find in @Label`) and the document container's `aria-label`. Defaults to `"document"`. |
| `Text` | `string` | The plain-text content to display and search. Replacing `Text` automatically recalculates matches. |
| `MatchCountChanged` | `EventCallback<int>` | Optional callback that notifies the parent component of the updated match count whenever the user edits the search query. |

Because the component manages its own query state, match offsets, active index, and focus transitions internally, the hosting page never has to wire up timers, JS interop references, or keyboard handlers.

---

## Built-In Behavior Out of the Box

Despite its small API, `FindInText` handles the details that separate a production-ready control from a basic text input wrapper:

- **Case-insensitive, non-overlapping matching** — Searching for `"null reference"` highlights `"null reference"`, `"NULL reference"`, and `"Null Reference"` alike, advancing past each match so repeated sequences (such as `"aa"` inside `"aaaa"`) produce clean, non-overlapping results.
- **Live match counter** — A native `<span role="status">` announces `"Enter a search phrase."`, `"No matches."`, or `"Match 2 of 5."` as the user searches and navigates.
- **Wrapping Previous / Next navigation** — Moving past the last match wraps smoothly to the first, and moving backward from the first wraps to the last. Both buttons automatically disable when there are no matches and support standard `Tab`, `Enter`, and `Space` activation.
- **Thoughtful focus management** — Typing in the search field never steals keyboard focus. Focus moves to the active `<mark class="active" tabindex="-1">` only when the user clicks or activates **Previous** or **Next**, allowing the browser to scroll the active match smoothly into view using CSS `scroll-margin-block`.
- **Selectable, safely encoded text** — Matches are sliced from the source string and rendered through standard Razor encoding rather than `MarkupString`. Text remains natively selectable, and HTML-looking strings like `<script>` display literally without any risk of script execution.
- **Clean parameter updates** — If the parent page swaps `Text` for a different note, `OnParametersSet` rebuilds the highlights and resets the active match automatically without firing a spurious `MatchCountChanged` callback.

---

## How It Works

The entire component lives in two files: `FindInText.razor` and its isolated stylesheet `FindInText.razor.css`.

### `FindInText.razor`

```razor
@using Microsoft.AspNetCore.Components
@using Microsoft.AspNetCore.Components.Web

<div class="find-in-text">
    <label>
        Find in @Label
        <input type="search"
               @bind="_query"
               @bind:event="oninput"
               @bind:after="Search" />
    </label>

    <div class="navigation">
        <button type="button" disabled="@(_matches.Count == 0)"
                @onclick="Previous">Previous</button>
        <button type="button" disabled="@(_matches.Count == 0)"
                @onclick="Next">Next</button>
        <span role="status">@Summary</span>
    </div>

    <div class="content" aria-label="@Label">
        @foreach (var part in Parts())
        {
            if (part.Match == _active && part.Match >= 0)
            {
                <mark class="active" tabindex="-1"
                      @ref="_activeElement">@part.Text</mark>
            }
            else if (part.Match >= 0)
            {
                <mark>@part.Text</mark>
            }
            else
            {
                @part.Text
            }
        }
    </div>
</div>

@code {
    [Parameter] public string Label { get; set; } = "document";
    [Parameter] public string Text { get; set; } = "";
    [Parameter] public EventCallback<int> MatchCountChanged { get; set; }

    private string _query = "";
    private string? _previousText;
    private readonly List<int> _matches = new();
    private int _active = -1;
    private bool _focusPending;
    private ElementReference _activeElement;

    private string Summary => string.IsNullOrWhiteSpace(_query)
        ? "Enter a search phrase."
        : _matches.Count == 0 ? "No matches."
        : $"Match {_active + 1} of {_matches.Count}.";

    protected override void OnParametersSet()
    {
        if (_previousText == Text) return;
        _previousText = Text;
        Rebuild();
    }

    private void Rebuild()
    {
        _matches.Clear();
        _focusPending = false;

        if (!string.IsNullOrWhiteSpace(_query))
        {
            var offset = 0;
            while (offset <= Text.Length - _query.Length)
            {
                var found = Text.IndexOf(
                    _query, offset, StringComparison.OrdinalIgnoreCase);
                if (found < 0) break;

                _matches.Add(found);
                offset = found + _query.Length;
            }
        }

        _active = _matches.Count == 0 ? -1 : 0;
    }

    private async Task Search()
    {
        Rebuild();
        await MatchCountChanged.InvokeAsync(_matches.Count);
    }

    private void Previous() => Move(-1);
    private void Next() => Move(1);

    private void Move(int direction)
    {
        if (_matches.Count == 0) return;
        _active = (_active + direction + _matches.Count) % _matches.Count;
        _focusPending = true;
    }

    private IEnumerable<(string Text, int Match)> Parts()
    {
        var offset = 0;
        for (var i = 0; i < _matches.Count; i++)
        {
            var start = _matches[i];
            yield return (Text[offset..start], -1);
            yield return (Text.Substring(start, _query.Length), i);
            offset = start + _query.Length;
        }
        yield return (Text[offset..], -1);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_focusPending) return;
        _focusPending = false;
        await _activeElement.FocusAsync();
    }
}
```

Two Blazor features keep the implementation concise and reliable:

1. **`@bind:event="oninput"` with `@bind:after="Search"`** keeps search results live on every keystroke while letting Blazor update `_query` before invoking `Search()`.
2. **`ElementReference.FocusAsync()` in `OnAfterRenderAsync`** waits until the active `<mark>` has been rendered before shifting focus, eliminating race conditions and removing the need for custom scroll or focus scripts.

---

## Scoped Styling and Accessibility

Component CSS isolation (`FindInText.razor.css`) keeps styles self-contained and easy to adopt in any existing design system:

- **Generous hit targets** — Inputs and buttons default to `min-block-size: 2.75rem` (44px) for comfortable touch and pointer interaction.
- **Clear visual distinction** — Passive matches use a soft yellow highlight (`#fef08a`), while the active match stands out with a warm amber fill (`#fed7aa`) and a high-contrast outline (`#9a3412`), so users do not rely on subtle shade differences alone.
- **Readable wrapping and scrolling** — `white-space: pre-wrap` preserves line breaks from the original note, `overflow-wrap: anywhere` prevents long URLs or stack traces from breaking narrow mobile layouts, and `scroll-margin-block` keeps focused matches comfortably away from the scroll container edges.
- **Explicit keyboard focus** — High-contrast `:focus-visible` outlines on inputs and buttons ensure keyboard users always know where focus sits.

---

## Knowing When to Use It

`FindInText` is intentionally focused:

- **Great fit:** Incident reports, bug journals, release notes, audit notes, and knowledge-base entries measured in kilobytes.
- **Out of scope:** Rich HTML or rendered Markdown searching, regex queries, and multi-megabyte log streams (which benefit from virtualization or server-side indexed search).

Staying within those boundaries is what keeps the component fast, predictable, and effortless to drop into a Blazor project.

---

## Verifying Edge Cases

Because `FindInText` has no custom JavaScript dependencies, it is straightforward to verify with bUnit alongside a quick manual keyboard pass:

- Case-insensitive matches, adjacent matches (`"aa"` in `"aaaa"`), and phrases spanning line breaks.
- Empty or whitespace-only queries, queries with no results, and queries longer than the document.
- Previous/Next wrap-around with both a single match and multiple matches.
- Typing retains focus in the search input; Previous/Next moves focus to the active match and scrolls it into view.
- Clearing the query removes all `<mark>` elements without altering the note text.
- HTML-looking strings (`<script>`, `<b>`) render strictly as plain text.
- Swapping the `Text` parameter rebuilds highlights without raising `MatchCountChanged`.

---

## Summary

If your Blazor application needs scoped search inside plain-text notes, `FindInText` gives you highlighting, match navigation, keyboard focus management, and accessibility in roughly 100 lines of idiomatic Razor and C#. Drop `<FindInText Label="..." Text="..." />` onto an interactive page, wire up `MatchCountChanged` if the parent needs the count, and you are ready to ship.

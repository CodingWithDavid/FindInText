# FindInText

A lightweight, zero-JavaScript Blazor component (.NET 11) for searching within plain-text notes, highlighting every literal match, and jumping between matches with accessible keyboard navigation.

## Features

- **Case-insensitive literal matching** with non-overlapping highlights (including phrases spanning line breaks).
- **Live match counter** announced via `role="status"` (`"Enter a search phrase."`, `"No matches."`, `"Match 2 of 5."`).
- **Previous / Next navigation** that wraps around at either end and disables automatically when there are no matches.
- **Accessible focus management**: typing keeps focus in the search input; activating **Previous** or **Next** moves focus to the active `<mark>` so the browser scrolls it into view (`scroll-margin-block`).
- **Safe plain-text rendering**: matches are rendered through normal Razor encoding so text remains selectable and HTML-looking strings display literally.
- **Zero external dependencies**: no custom JavaScript, NuGet packages, event listeners, or disposal logic required.

## Usage

Use `FindInText` on any interactive Blazor page (for example, `@rendermode InteractiveServer`):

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

### Parameters

| Parameter | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `Label` | `string` | `"document"` | Label text used for the search input (`Find in @Label`) and the scrollable content container's `aria-label`. |
| `Text` | `string` | `""` | Plain-text document to render and search. Replacing `Text` rebuilds matches automatically without firing `MatchCountChanged`. |
| `MatchCountChanged` | `EventCallback<int>` | — | Invoked with the current match count after user search input. |

## Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/) (`11.0.100` or later)

## Getting Started

Run the interactive demo app:

```powershell
dotnet run --project src/FindInText
```

Then open the local URL printed in the terminal (default `http://localhost:5280` or `https://localhost:7078`).

Build the solution:

```powershell
dotnet build
```

Run the bUnit test suite:

```powershell
dotnet test
```

## Solution Structure

```text
FindInText.slnx
├── README.md
├── blog-post.md                              # Companion article on building and using FindInText
├── src/
│   └── FindInText/                           # .NET 11 Blazor Web App (Interactive Server)
│       ├── Components/
│       │   ├── FindInText.razor              # Core reusable component
│       │   ├── FindInText.razor.css          # Scoped component styles
│       │   └── Pages/
│       │       ├── Home.razor                # Interactive showcase with sample notes
│       │       └── Home.razor.css
│       └── wwwroot/app.css
└── tests/
    └── FindInText.Tests/                     # xUnit + bUnit component test suite
        └── FindInTextTests.cs
```

## Boundaries

`FindInText` is designed as a plain-text viewer for individual notes (incident reports, bug journals, research notes) rather than a rich HTML/Markdown search engine or a multi-megabyte log viewer.

using WhatYouSay.Web.Components.Shared;

namespace WhatYouSay.Web.Components.Pages.StyleTilePage;

public partial class StyleTilePage
{
    private static readonly IReadOnlyList<Crumb> mCrumbs =
    [
        Breadcrumb.Home(),
        new Crumb { Text = "Style" },
    ];

    private static readonly IReadOnlyList<Swatch> Grounds =
    [
        new Swatch { Name = "Page", Token = "--page-bg" },
        new Swatch { Name = "Panel", Token = "--panel-bg" },
        new Swatch { Name = "Sunken", Token = "--sunken-bg" },
        new Swatch { Name = "Text", Token = "--text" },
        new Swatch { Name = "Quiet", Token = "--text-quiet" },
        new Swatch { Name = "Line", Token = "--line" },
        new Swatch { Name = "Accent", Token = "--accent" },
    ];

    private static readonly DateTimeOffset SampleTime = new(2026, 9, 3, 14, 20, 0, TimeSpan.Zero);

    private static readonly IReadOnlyList<PageWidth> Widths =
    [
        new PageWidth() { Token = "--page-width", Use = "anything with columns or a table" },
        new PageWidth() { Token = "--narrow-width", Use = "one column of reading, or a form" },
    ];

    private static readonly IReadOnlyList<Gap> Gaps =
    [
        new Gap() { Token = "--section-gap", Use = "between a page's sections, and between columns" },
        new Gap() { Token = "--panel-gap", Use = "between panels in a list" },
        new Gap() { Token = "--stack-gap", Use = "between a heading and what follows it" },
        new Gap() { Token = "--field-gap", Use = "between a label and its input" },
    ];

    private sealed record PageWidth
    {
        public required string Token { get; init; }

        public required string Use { get; init; }
    }

    private sealed record Gap
    {
        public required string Token { get; init; }

        public required string Use { get; init; }
    }

    private sealed record Swatch
    {
        public required string Name { get; init; }

        public required string Token { get; init; }
    }
}

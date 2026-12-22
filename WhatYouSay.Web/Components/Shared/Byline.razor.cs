using Microsoft.AspNetCore.Components;

namespace WhatYouSay.Web.Components.Shared;

/// <summary>Who wrote something, and when.</summary>
public partial class Byline
{
    /// <summary>Null when the author gave no name.</summary>
    [Parameter]
    public string? Author { get; set; }

    /// <summary>False in a list of the reader's own responses, where the name would only repeat.</summary>
    [Parameter]
    public bool ShowsAuthor { get; set; } = true;

    /// <summary>Null when the topic records no timing.</summary>
    [Parameter]
    public DateTimeOffset? At { get; set; }

    [Parameter]
    public bool IsEdited { get; set; }
}

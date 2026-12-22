using Microsoft.AspNetCore.Components;

namespace WhatYouSay.Web.Components.Shared;

/// <summary>The name of someone who wrote something, or "anonymous".</summary>
public partial class AuthorName
{
    /// <summary>Null when the author gave no name.</summary>
    [Parameter]
    [EditorRequired]
    public string? Name { get; set; }

    /// <summary>False where many names sit together, so that they look like the text around them.</summary>
    [Parameter]
    public bool StandsOut { get; set; } = true;

    private string? Emphasis =>
        (this.StandsOut, this.Name) switch
        {
            (false, _) => null,
            (true, null) => "quiet",
            (true, _) => "loud",
        };
}

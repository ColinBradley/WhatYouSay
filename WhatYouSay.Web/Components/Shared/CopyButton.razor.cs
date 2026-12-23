using Microsoft.AspNetCore.Components;

namespace WhatYouSay.Web.Components.Shared;

/// <summary>
/// A button that copies what a text field holds. The script beside it does the copying,
/// so it works on a static page.
/// </summary>
public partial class CopyButton
{
    [Parameter]
    [EditorRequired]
    public string Label { get; set; } = string.Empty;

    /// <summary>The id of the text field to copy from.</summary>
    [Parameter]
    [EditorRequired]
    public string Source { get; set; } = string.Empty;
}

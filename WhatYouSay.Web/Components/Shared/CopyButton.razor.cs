using Microsoft.AspNetCore.Components;

namespace WhatYouSay.Web.Components.Shared;

/// <summary>
/// A button that copies what a text field holds, or the address of a link. The script beside it does the copying,
/// so it works on a static page.
/// </summary>
public partial class CopyButton
{
    /// <summary>The button's text. With <see cref="ShowsIcon"/>, its tooltip and accessible name instead.</summary>
    [Parameter]
    [EditorRequired]
    public string Label { get; set; } = string.Empty;

    /// <summary>The id of the text field or link to copy from.</summary>
    [Parameter]
    [EditorRequired]
    public string Source { get; set; } = string.Empty;

    /// <summary>Whether the button is only an icon, to sit beside a link.</summary>
    [Parameter]
    public bool ShowsIcon { get; set; }
}

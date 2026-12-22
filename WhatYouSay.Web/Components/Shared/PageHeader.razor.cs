using Microsoft.AspNetCore.Components;

namespace WhatYouSay.Web.Components.Shared;

/// <summary>The title band at the top of a page.</summary>
public partial class PageHeader
{
    [Parameter]
    [EditorRequired]
    public string Title { get; set; } = string.Empty;

    /// <summary>The line under the title, such as a topic's description. Null or empty renders nothing.</summary>
    [Parameter]
    public string? Subtitle { get; set; }

    /// <summary>Tags that sit beside the title.</summary>
    [Parameter]
    public RenderFragment? Status { get; set; }

    /// <summary>Buttons and links at the far end of the title's row.</summary>
    [Parameter]
    public RenderFragment? Actions { get; set; }

    /// <summary>Anything that belongs under the subtitle.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }
}

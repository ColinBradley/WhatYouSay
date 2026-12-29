using Microsoft.AspNetCore.Components;
using WhatYouSay.Web.Components.Shared;

namespace WhatYouSay.Web.Components.Pages.SummaryPage;

/// <summary>
/// Tells the topic page's viewer what to do next, or what the topic is waiting for.
/// Renders nothing once the topic has closed and has a summary.
/// Sits inside a <see cref="TopicFeed"/> that loads the viewer's own response.
/// </summary>
public partial class TopicNotice
{
    [CascadingParameter]
    public TopicView View { get; set; } = default!;

    [Parameter]
    public bool IsAdmin { get; set; }

    /// <summary>The respond page's absolute URL, for an admin to share.</summary>
    [Parameter]
    [EditorRequired]
    public string RespondUrl { get; set; } = string.Empty;

    private string RespondPath =>
        $"/topics/{this.View.Topic.Code}/respond";
}

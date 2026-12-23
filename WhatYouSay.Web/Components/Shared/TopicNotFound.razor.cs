using Microsoft.AspNetCore.Components;

namespace WhatYouSay.Web.Components.Shared;

/// <summary>
/// The body of a topic page whose code matches no topic. Showing it makes the response a 404.
/// The page must be static, because a circuit has no response to set a status on.
/// </summary>
public partial class TopicNotFound
{
    [Parameter]
    [EditorRequired]
    public string Code { get; set; } = string.Empty;

    [CascadingParameter]
    public HttpContext HttpContext { get; set; } = default!;

    protected override void OnInitialized()
    {
        var response = this.HttpContext.Response;

        // Set as the response starts, because Blazor discards the output of a page that has
        // already set a 404. The reader would then get the general "Page not found" page.
        response.OnStarting(() =>
        {
            response.StatusCode = StatusCodes.Status404NotFound;

            return Task.CompletedTask;
        });
    }
}

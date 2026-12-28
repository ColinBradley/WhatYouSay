using Microsoft.AspNetCore.Components;
using WhatYouSay.Data;

namespace WhatYouSay.Web.Components.Shared;

/// <summary>
/// The respond page below its form. It lists the responder's own responses when the form leaves
/// any of them out, and everyone's where the topic's responses are public.
/// It is interactive, so reacting and live updates never reload the static form
/// or lose what is typed into it.
/// </summary>
public partial class RespondFeed
{
    [Parameter]
    [EditorRequired]
    public Guid TopicId { get; set; }

    [Parameter]
    [EditorRequired]
    public string Code { get; set; } = string.Empty;

    [Parameter]
    [EditorRequired]
    public string ReactorToken { get; set; } = string.Empty;

    /// <summary>The response whose stored text is open in the form. Null when there is none.</summary>
    [Parameter]
    public Guid? EditingId { get; set; }

    /// <summary>
    /// Why one of the responder's own responses cannot be opened in the form, or null when it can.
    /// </summary>
    private string? OpenBlockedReason(Response response) =>
        response.Id == this.EditingId ? "This is the response in the form above." : null;
}

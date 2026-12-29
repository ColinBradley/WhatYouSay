using Microsoft.AspNetCore.Components;

namespace WhatYouSay.Web.Components.Pages.RespondPage;

/// <summary>
/// The respond page below its form: everyone's responses, where the topic's responses are public.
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
}

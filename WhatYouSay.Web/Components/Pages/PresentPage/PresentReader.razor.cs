using Microsoft.AspNetCore.Components;
using WhatYouSay.Services;
using WhatYouSay.Web.Components.Shared;

namespace WhatYouSay.Web.Components.Pages.PresentPage;

/// <summary>
/// The presentation page's live body: the topic and the parts of it that the admin chose.
/// Sized to the screen for projecting.
/// Interactive, inside the static shell that mints the responder cookie.
/// </summary>
public partial class PresentReader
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

    /// <summary>The respond page's absolute URL, which the QR code encodes.</summary>
    [Parameter]
    [EditorRequired]
    public string JoinUrl { get; set; } = string.Empty;

    /// <summary>Whether the join panel warns that no public address is configured.</summary>
    [Parameter]
    public bool ShowsFallbackWarning { get; set; }

    /// <summary>The CSS classes that lay out the parts on show. PresentReader.razor.css describes each layout.</summary>
    private static string LayoutFor(PresentationParts parts)
    {
        var hasSummary = parts.Overview || parts.NoteTree;

        return (parts.JoinPanel, parts.Responses, hasSummary) switch
        {
            (true, true, true) => "join-below",
            (true, true, false) => "join-below single",
            (true, false, false) => "join-alone",
            (true, false, true) => "join-beside large",
            (false, true, true) => "side-by-side",
            (false, false, true) => "single large",
            _ => "single",
        };
    }

    /// <summary>
    /// The view that the parts read. Quotes and notes link to each other only when the page shows both.
    /// </summary>
    private static TopicView Linking(TopicView view, PresentationParts parts)
    {
        var linked = parts.Responses && parts.NoteTree;

        return view with
        {
            ListsResponses = parts.Responses,
            References = linked ? view.References : TopicView.NoReferences,
        };
    }
}

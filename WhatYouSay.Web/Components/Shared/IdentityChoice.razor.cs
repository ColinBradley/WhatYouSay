using Microsoft.AspNetCore.Components;
using WhatYouSay.Data;

namespace WhatYouSay.Web.Components.Shared;

/// <summary>
/// The choice of whether a topic asks for names, for use inside a form. Posts the chosen
/// <see cref="ResponseIdentity"/> as <c>Identity</c>, or nothing while it is disabled.
/// </summary>
public partial class IdentityChoice
{
    [Parameter]
    [EditorRequired]
    public ResponseIdentity Value { get; set; }

    /// <summary>Raised with the new choice in an interactive component. A static page reads the posted form.</summary>
    [Parameter]
    public EventCallback<ResponseIdentity> ValueChanged { get; set; }

    /// <summary>Why the choice is disabled, shown as a tooltip. Null when it can be changed.</summary>
    [Parameter]
    public string? DisabledReason { get; set; }

    /// <summary>A note below the options.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    private static string Explain(ResponseIdentity identity)
    {
        return identity switch
        {
            ResponseIdentity.Required => "Everyone has to give a name.",
            ResponseIdentity.Optional => "People can leave the name blank.",
            _ => "No name is asked for or stored.",
        };
    }
}

using Microsoft.AspNetCore.Components;

namespace WhatYouSay.Web.Components.Shared;

/// <summary>
/// A short confirmation at the top corner of the page, which fades away by itself.
/// Use it on a static page, for the outcome of a form post that redirected.
/// Anything the reader must act on or remember belongs in a notice on the page instead.
/// </summary>
public partial class Toast
{
    [Parameter]
    [EditorRequired]
    public string Message { get; set; } = string.Empty;
}

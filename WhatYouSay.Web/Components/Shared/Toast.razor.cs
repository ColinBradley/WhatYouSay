namespace WhatYouSay.Web.Components.Shared;

/// <summary>
/// Short confirmations at the top corner of the page, which fade away by themselves. For an
/// interactive component, which keeps a reference to it and calls <see cref="Show"/>.
/// Anything the reader must act on or remember belongs in a notice on the page instead.
/// </summary>
public partial class Toast
{
    private string? mMessage;

    private int mShown;

    /// <summary>Shows a message in place of any earlier one.</summary>
    public void Show(string message)
    {
        mMessage = message;
        mShown++;

        this.StateHasChanged();
    }
}

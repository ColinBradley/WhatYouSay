using Microsoft.AspNetCore.Components;

namespace WhatYouSay.Web.Components.Shared;

/// <summary>
/// A button for something that cannot be undone. Pressing it asks <see cref="Question"/> first.
/// Agreeing raises <see cref="OnConfirm"/>. Without a handler it submits the form around the button
/// instead, with <see cref="Name"/> and <see cref="Value"/>, which works on a static page.
/// </summary>
public partial class ConfirmButton
{
    private readonly string mDialogId = $"confirm-{Guid.NewGuid():N}";

    private readonly string mQuestionId = $"question-{Guid.NewGuid():N}";

    /// <summary>What the button does, such as "Delete". The button that agrees says the same.</summary>
    [Parameter]
    [EditorRequired]
    public string Label { get; set; } = string.Empty;

    [Parameter]
    [EditorRequired]
    public string Question { get; set; } = string.Empty;

    [Parameter]
    public EventCallback OnConfirm { get; set; }

    [Parameter]
    public string? Name { get; set; }

    [Parameter]
    public string? Value { get; set; }

    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>A tooltip, which says why when the button is disabled.</summary>
    [Parameter]
    public string? Title { get; set; }

    /// <summary>Extra classes for the button that asks.</summary>
    [Parameter]
    public string? Class { get; set; }
}

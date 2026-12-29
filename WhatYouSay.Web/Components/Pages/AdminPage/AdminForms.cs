using WhatYouSay.Data;

namespace WhatYouSay.Web.Components.Pages.AdminPage;

/// <summary>What the admin has chosen in the settings form, saved or not.</summary>
internal sealed record SettingsForm
{
    public bool AcceptsResponses { get; set; }

    public bool AreResponsesPublic { get; set; }

    public bool IsPubliclyListed { get; set; }

    public ResponseIdentity Identity { get; set; }

    public bool RecordsTiming { get; set; }

    public static SettingsForm From(Topic topic)
    {
        return new SettingsForm()
        {
            AcceptsResponses = topic.IsAcceptingResponses,
            AreResponsesPublic = topic.AreResponsesPublic,
            IsPubliclyListed = topic.IsPubliclyListed,
            Identity = topic.ResponseIdentity,
            RecordsTiming = topic.RecordsTiming,
        };
    }

    /// <summary>
    /// A copy that takes what is stored now, except in the fields where this form differs from
    /// <paramref name="before"/>, what was stored until now. Those hold unsaved changes.
    /// </summary>
    public SettingsForm Rebase(SettingsForm before, SettingsForm now)
    {
        return new SettingsForm()
        {
            AcceptsResponses = UnsavedOr(chosen: this.AcceptsResponses, before: before.AcceptsResponses, now: now.AcceptsResponses),
            AreResponsesPublic = UnsavedOr(chosen: this.AreResponsesPublic, before: before.AreResponsesPublic, now: now.AreResponsesPublic),
            IsPubliclyListed = UnsavedOr(chosen: this.IsPubliclyListed, before: before.IsPubliclyListed, now: now.IsPubliclyListed),
            Identity = UnsavedOr(chosen: this.Identity, before: before.Identity, now: now.Identity),
            RecordsTiming = UnsavedOr(chosen: this.RecordsTiming, before: before.RecordsTiming, now: now.RecordsTiming),
        };
    }

    /// <summary>The chosen value when it is an unsaved change, or else the one stored now.</summary>
    internal static T UnsavedOr<T>(T chosen, T before, T now) =>
        EqualityComparer<T>.Default.Equals(chosen, before) ? now : chosen;
}

/// <summary>What the admin has chosen in the presentation form, saved or not.</summary>
internal sealed record PresentationForm
{
    public bool JoinPanel { get; set; }

    public bool Highlight { get; set; }

    public bool Responses { get; set; }

    public bool Overview { get; set; }

    public bool NoteTree { get; set; }

    public static PresentationForm From(Topic topic)
    {
        return new PresentationForm()
        {
            JoinPanel = topic.PresentsJoinPanel,
            Highlight = topic.PresentsHighlight,
            Responses = topic.PresentsResponses,
            Overview = topic.PresentsOverview,
            NoteTree = topic.PresentsNoteTree,
        };
    }

    /// <inheritdoc cref="SettingsForm.Rebase"/>
    public PresentationForm Rebase(PresentationForm before, PresentationForm now)
    {
        return new PresentationForm()
        {
            JoinPanel = SettingsForm.UnsavedOr(chosen: this.JoinPanel, before: before.JoinPanel, now: now.JoinPanel),
            Highlight = SettingsForm.UnsavedOr(chosen: this.Highlight, before: before.Highlight, now: now.Highlight),
            Responses = SettingsForm.UnsavedOr(chosen: this.Responses, before: before.Responses, now: now.Responses),
            Overview = SettingsForm.UnsavedOr(chosen: this.Overview, before: before.Overview, now: now.Overview),
            NoteTree = SettingsForm.UnsavedOr(chosen: this.NoteTree, before: before.NoteTree, now: now.NoteTree),
        };
    }
}

/// <summary>What the admin has chosen in the summary form, saved or not.</summary>
internal sealed record SummaryForm
{
    public SummaryPolicy Policy { get; set; }

    public bool IsPaused { get; set; }

    public string? ExpectedFeedback { get; set; }

    public string? SummarisingInstructions { get; set; }

    public string? LengthTarget { get; set; }

    public static SummaryForm From(Topic topic, bool isPaused)
    {
        // Clearing a text box leaves an empty string, so nothing stored has to look the same.
        return new SummaryForm()
        {
            Policy = topic.SummaryPolicy,
            IsPaused = isPaused,
            ExpectedFeedback = topic.ExpectedFeedback ?? string.Empty,
            SummarisingInstructions = topic.SummarisingInstructions ?? string.Empty,
            LengthTarget = topic.SummaryLengthTarget ?? string.Empty,
        };
    }

    /// <inheritdoc cref="SettingsForm.Rebase"/>
    public SummaryForm Rebase(SummaryForm before, SummaryForm now)
    {
        return new SummaryForm()
        {
            Policy = SettingsForm.UnsavedOr(chosen: this.Policy, before: before.Policy, now: now.Policy),
            IsPaused = SettingsForm.UnsavedOr(chosen: this.IsPaused, before: before.IsPaused, now: now.IsPaused),
            ExpectedFeedback = SettingsForm.UnsavedOr(chosen: this.ExpectedFeedback, before: before.ExpectedFeedback, now: now.ExpectedFeedback),
            SummarisingInstructions = SettingsForm.UnsavedOr(
                chosen: this.SummarisingInstructions, before: before.SummarisingInstructions, now: now.SummarisingInstructions),
            LengthTarget = SettingsForm.UnsavedOr(chosen: this.LengthTarget, before: before.LengthTarget, now: now.LengthTarget),
        };
    }
}

/// <summary>The forms on the admin page, and a token that is shown only once.</summary>
internal sealed record UnsavedWork
{
    public required SettingsForm Settings { get; init; }

    public required SettingsForm StoredSettings { get; init; }

    public required PresentationForm Presentation { get; init; }

    public required PresentationForm StoredPresentation { get; init; }

    public required SummaryForm Summary { get; init; }

    public required SummaryForm StoredSummary { get; init; }

    public string? NewToken { get; init; }
}

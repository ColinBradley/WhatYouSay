using WhatYouSay.Auth;
using WhatYouSay.Data;

namespace WhatYouSay.Web.Components.Pages;

/// <summary>What the admin page's settings form shows or posts.</summary>
internal sealed record SettingsForm
{
    public required bool AcceptsResponses { get; init; }

    public required bool AreResponsesPublic { get; init; }

    public required bool IsPubliclyListed { get; init; }

    public required ResponseIdentity Identity { get; init; }

    public required bool RecordsTiming { get; init; }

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
    /// Changes whenever any of the values does. The page posts back the fingerprint of the stored
    /// values it was loaded with, which shows whether they have changed since.
    /// </summary>
    public string Fingerprint() =>
        Secrets.HashToken(this.ToString());
}

/// <summary>What the admin page's summary form shows or posts.</summary>
internal sealed record SummaryForm
{
    public required SummaryPolicy Policy { get; init; }

    public required bool IsPaused { get; init; }

    public required string? ExpectedFeedback { get; init; }

    public required string? SummarisingInstructions { get; init; }

    public required string? SummaryLengthTarget { get; init; }

    public static SummaryForm From(Topic topic, bool isPaused)
    {
        return new SummaryForm()
        {
            Policy = topic.SummaryPolicy,
            IsPaused = isPaused,
            ExpectedFeedback = topic.ExpectedFeedback,
            SummarisingInstructions = topic.SummarisingInstructions,
            SummaryLengthTarget = topic.SummaryLengthTarget,
        };
    }

    /// <inheritdoc cref="SettingsForm.Fingerprint"/>
    public string Fingerprint() =>
        Secrets.HashToken(this.ToString());
}

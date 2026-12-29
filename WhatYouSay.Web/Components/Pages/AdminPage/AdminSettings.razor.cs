using Microsoft.AspNetCore.Components;
using WhatYouSay.Data;
using WhatYouSay.Services;
using WhatYouSay.Web.Api;
using WhatYouSay.Web.Components.Shared;
using WhatYouSay.Web.Live;
using WhatYouSay.Web.Presentation;

namespace WhatYouSay.Web.Components.Pages.AdminPage;

/// <summary>
/// The admin page's settings. Interactive, so saving one form never loses what is typed in
/// another. Reloads whenever anything on the topic changes, keeping every unsaved change.
/// </summary>
public partial class AdminSettings : IDisposable
{
    private const string ResponsesSection = "responses";

    private const string PresentingSection = "presenting";

    private const string SummarySection = "summary";

    /// <summary>The section with the summariser's token and prompt, which other pages link to.</summary>
    internal const string ConnectSection = "connect";

    /// <summary>Null before the first load.</summary>
    private Topic? mTopic;

    private SettingsForm mSettings = new();

    /// <summary>The settings as the last load found them.</summary>
    private SettingsForm mStoredSettings = new();

    private PresentationForm mPresentation = new();

    /// <summary>The presentation as the last load found it.</summary>
    private PresentationForm mStoredPresentation = new();

    private SummaryForm mSummary = new();

    /// <summary>The summary settings as the last load found them.</summary>
    private SummaryForm mStoredSummary = new();

    private string? mError;

    /// <summary>The section that the refused change was made in, which shows the error.</summary>
    private string? mErrorSection;

    private string? mNewToken;

    private string? mRunnerSetup;

    private bool mCanChangeIdentityAndTiming;

    private string? mFixedReason;

    private Summary? mLiveSummary;

    private Toast? mToast;

    private IDisposable? mSubscription;

    private PersistingComponentStateSubscription mPersisting;

    /// <summary>
    /// Counts loads started. A load that finishes after a later one started is dropped, because
    /// loads overlap whenever one awaits the database.
    /// </summary>
    private int mLoads;

    [Inject]
    private IServiceScopeFactory Scopes { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Inject]
    private TopicLiveUpdates Live { get; set; } = default!;

    [Inject]
    private CircuitReconnection Connection { get; set; } = default!;

    [Inject]
    private PersistentComponentState PersistentState { get; set; } = default!;

    [Inject]
    private PublicAddress Address { get; set; } = default!;

    [Parameter]
    [EditorRequired]
    public Guid TopicId { get; set; }

    [Parameter]
    [EditorRequired]
    public string Code { get; set; } = string.Empty;

    private bool IsLive =>
        mTopic?.SummaryPolicy == SummaryPolicy.Live;

    /// <summary>Whether the live summary is closed to the summariser until the admin resumes updates.</summary>
    private bool IsPaused =>
        this.IsLive && mLiveSummary is { IsAgentEditable: false };

    /// <summary>The site's address with no trailing slash, for the commands an admin copies.</summary>
    private string SiteUrl =>
        this.Address.Resolve(path: string.Empty, requestBase: this.Navigation.BaseUri).AbsoluteUri.TrimEnd('/');

    /// <summary>
    /// The prompt that carries the new token. Made afresh each time, because it also describes the
    /// topic's settings, which can change while it is shown.
    /// </summary>
    private string? Prompt =>
        mNewToken is null ? null : SummariserPrompt.For(mTopic!, baseUrl: this.SiteUrl, token: mNewToken);

    /// <summary>Why the presentation page cannot show responses, or null when it can.</summary>
    private string? PrivateReason =>
        mTopic!.AreResponsesPublic
            ? null
            : """Responses are not public. Switch on "Show the raw responses beside the summary" first.""";

    private string? PauseReason =>
        (this.IsLive, mLiveSummary) switch
        {
            (false, _) => "With review on, the summariser only writes drafts, so there is nothing to pause.",
            (_, null) => "There is no live summary yet.",
            _ => null,
        };

    protected override async Task OnInitializedAsync()
    {
        // Before the first load, so a change landing mid-load is not missed.
        mSubscription = this.Live.Subscribe(this.TopicId, this.OnChangedAsync);
        this.Connection.Reconnected += this.OnReconnected;

        mPersisting = this.PersistentState.RegisterOnPersisting(this.PersistUnsaved);
        this.RestoreUnsaved();

        await this.LoadAsync();
    }

    public void Dispose()
    {
        mPersisting.Dispose();
        mSubscription?.Dispose();
        this.Connection.Reconnected -= this.OnReconnected;
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// The site drops a page that has been offline for a few minutes, and starts it again when it
    /// returns. This keeps what would be lost.
    /// </summary>
    private Task PersistUnsaved()
    {
        this.PersistentState.PersistAsJson(nameof(AdminSettings), new UnsavedWork()
        {
            Settings = mSettings,
            StoredSettings = mStoredSettings,
            Presentation = mPresentation,
            StoredPresentation = mStoredPresentation,
            Summary = mSummary,
            StoredSummary = mStoredSummary,
            NewToken = mNewToken,
        });

        return Task.CompletedTask;
    }

    private void RestoreUnsaved()
    {
        if (this.PersistentState.TryTakeFromJson<UnsavedWork>(nameof(AdminSettings), out var unsaved) && unsaved is not null)
        {
            mSettings = unsaved.Settings;
            mStoredSettings = unsaved.StoredSettings;
            mPresentation = unsaved.Presentation;
            mStoredPresentation = unsaved.StoredPresentation;
            mSummary = unsaved.Summary;
            mStoredSummary = unsaved.StoredSummary;
            mNewToken = unsaved.NewToken;
        }
    }

    private Task OnChangedAsync()
    {
        return this.InvokeAsync(this.LoadAsync);
    }

    private void OnReconnected()
    {
        _ = this.InvokeAsync(this.LoadAsync);
    }

    private async Task LoadAsync()
    {
        var load = ++mLoads;

        await using (var scope = this.Scopes.CreateAsyncScope())
        {
            var admin = scope.ServiceProvider.GetRequiredService<TopicAdminService>();
            var summaries = scope.ServiceProvider.GetRequiredService<SummaryService>();

            var topic = await this.RequireTopicAsync(scope.ServiceProvider);
            var liveSummary = await summaries.FindLiveAsync(topic.Id);
            var canChangeIdentityAndTiming = await admin.CanChangeIdentityAndTimingAsync(topic);

            if (load != mLoads)
            {
                return;
            }

            mTopic = topic;
            mLiveSummary = liveSummary;
            mCanChangeIdentityAndTiming = canChangeIdentityAndTiming;
        }

        mRunnerSetup = RunnerSetup.For(mTopic, this.SiteUrl, this.Address.IsConfigured);
        mFixedReason = mCanChangeIdentityAndTiming
            ? null
            : "This can't be changed. Responses have already been recorded.";

        this.TakeForms(mTopic);
        this.StateHasChanged();
    }

    /// <summary>Brings the forms up to date with what is stored, keeping every unsaved change.</summary>
    private void TakeForms(Topic topic)
    {
        var settings = SettingsForm.From(topic);
        var presentation = PresentationForm.From(topic);
        var summary = SummaryForm.From(topic, this.IsPaused);

        mSettings = mSettings.Rebase(before: mStoredSettings, now: settings);
        mPresentation = mPresentation.Rebase(before: mStoredPresentation, now: presentation);
        mSummary = mSummary.Rebase(before: mStoredSummary, now: summary);

        mStoredSettings = settings;
        mStoredPresentation = presentation;
        mStoredSummary = summary;

        if (!mCanChangeIdentityAndTiming)
        {
            // The form disables both now, so nobody could undo an unsaved change to them.
            mSettings.Identity = settings.Identity;
            mSettings.RecordsTiming = settings.RecordsTiming;
        }

        if (!topic.AreResponsesPublic)
        {
            // Likewise, the form disables both of these now.
            mPresentation.Responses = presentation.Responses;
            mPresentation.Highlight = presentation.Highlight;
        }

        if (this.PauseReason is not null)
        {
            // Likewise, the form disables pausing now.
            mSummary.IsPaused = summary.IsPaused;
        }
    }

    private async Task SaveSettingsAsync()
    {
        if (await this.RunAsync(ResponsesSection, async (admin, topic) =>
        {
            var saving = mSettings with { };

            await admin.UpdateSettingsAsync(
                topic,
                isAcceptingResponses: saving.AcceptsResponses,
                isPubliclyListed: saving.IsPubliclyListed,
                areResponsesPublic: saving.AreResponsesPublic,
                identity: saving.Identity,
                recordsTiming: saving.RecordsTiming);

            // Stored now, so the next load takes the stored values instead of seeing unsaved changes.
            mStoredSettings = saving;
        }))
        {
            mToast?.Show("Settings saved.");
        }
    }

    private async Task SavePresentationAsync()
    {
        if (await this.RunAsync(PresentingSection, async (admin, topic) =>
        {
            var saving = mPresentation with { };

            await admin.UpdatePresentationAsync(
                topic,
                new PresentationParts()
                {
                    Overview = saving.Overview,
                    NoteTree = saving.NoteTree,
                    Responses = saving.Responses,
                    JoinPanel = saving.JoinPanel,
                    Highlight = saving.Highlight,
                });

            mStoredPresentation = saving;
        }))
        {
            mToast?.Show("Presentation saved.");
        }
    }

    private async Task SaveSummarySettingsAsync()
    {
        if (await this.RunAsync(SummarySection, async (admin, topic) =>
        {
            var saving = mSummary with { };

            await admin.UpdateSummarySettingsAsync(
                topic,
                saving.Policy,
                saving.IsPaused,
                expectedFeedback: saving.ExpectedFeedback,
                summarisingInstructions: saving.SummarisingInstructions,
                summaryLengthTarget: saving.LengthTarget);

            mStoredSummary = saving;
        }))
        {
            mToast?.Show("Summary settings saved.");
        }
    }

    private async Task RegenerateTokenAsync()
    {
        await this.RunAsync(ConnectSection, async (admin, topic) =>
        {
            mNewToken = await admin.RegenerateSummariserTokenAsync(topic);
        });
    }

    /// <summary>
    /// Runs one change in a DI scope of its own, then publishes it. Returns false when the change
    /// was refused. A refusal shows its reason in the section, and reloads.
    /// </summary>
    private async Task<bool> RunAsync(string section, Func<TopicAdminService, Topic, Task> action)
    {
        mError = null;
        mErrorSection = null;

        try
        {
            await using var scope = this.Scopes.CreateAsyncScope();
            var topic = await this.RequireTopicAsync(scope.ServiceProvider);

            // A form saves every field in it, so this stops it undoing a change that no load has shown yet.
            mTopic = topic;
            mLiveSummary = await scope.ServiceProvider.GetRequiredService<SummaryService>().FindLiveAsync(topic.Id);
            this.TakeForms(topic);

            await action(scope.ServiceProvider.GetRequiredService<TopicAdminService>(), topic);
        }
        catch (InvalidOperationException refused)
        {
            mError = refused.Message;
            mErrorSection = section;

            await this.LoadAsync();

            return false;
        }

        // This circuit is a subscriber too, so its own reload comes back through the publish.
        this.Live.Publish(this.TopicId);

        return true;
    }

    private async Task<Topic> RequireTopicAsync(IServiceProvider services)
    {
        return await services.GetRequiredService<TopicService>().FindByCodeAsync(this.Code)
            ?? throw new InvalidOperationException("This topic no longer exists.");
    }

    /// <summary>A link to one section. A bare fragment would resolve against the site's base address.</summary>
    private string SectionUrl(string section) =>
        $"/topics/{this.Code}/admin#{section}";
}

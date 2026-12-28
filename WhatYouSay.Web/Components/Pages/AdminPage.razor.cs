using Microsoft.AspNetCore.Components;
using WhatYouSay.Data;
using WhatYouSay.Services;
using WhatYouSay.Web.Auth;
using WhatYouSay.Web.Components.Shared;
using WhatYouSay.Web.Api;
using WhatYouSay.Web.Live;
using WhatYouSay.Web.Presentation;

namespace WhatYouSay.Web.Components.Pages;

public partial class AdminPage
{
    private const string ResponsesSection = "responses";

    private const string PresentingSection = "presenting";

    private const string SummarySection = "summary";

    /// <summary>The section with the summariser's token and prompt, which other pages link to.</summary>
    internal const string ConnectSection = "connect";

    private Topic? mTopic;

    private string? mSavedMessage;

    private bool mIsAdmin;

    private string? mError;

    private string? mNewToken;

    private string? mPrompt;

    private string? mRunnerSetup;

    private bool mCanChangeIdentityAndTiming;

    private string? mFixedReason;

    private int mResponseCount;

    private int mFrozenCount;

    private int mSummaryCount;

    private Summary? mLiveSummary;

    private IReadOnlyList<Crumb> mCrumbs = [];

    [Inject]
    private TopicService Topics { get; set; } = default!;

    [Inject]
    private TopicAdminService Admin { get; set; } = default!;

    [Inject]
    private SummaryService Summaries { get; set; } = default!;

    [Inject]
    private TopicLiveUpdates Live { get; set; } = default!;

    [Inject]
    private AdminSession Session { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Inject]
    private PublicAddress Address { get; set; } = default!;

    /// <summary>Holds what was just saved until the page that follows the redirect confirms it.</summary>
    [CascadingParameter]
    private ITempData TempData { get; set; } = default!;

    [Parameter]
    public string Code { get; set; } = string.Empty;

    [SupplyParameterFromForm(FormName = "admin-signin")]
    public string? Password { get; set; }

    [SupplyParameterFromForm(FormName = "admin-settings")]
    public bool IsPubliclyListed { get; set; }

    [SupplyParameterFromForm(FormName = "admin-settings")]
    public bool AreResponsesPublic { get; set; }

    [SupplyParameterFromForm(FormName = "admin-settings")]
    public ResponseIdentity? Identity { get; set; }

    /// <summary>
    /// Whether the posted form let the admin choose about responses. The topic may have changed
    /// since that form was loaded, so the topic's own setting cannot say.
    /// </summary>
    [SupplyParameterFromForm(FormName = "admin-presentation")]
    public bool OffersResponses { get; set; }

    [SupplyParameterFromForm(FormName = "admin-presentation")]
    public bool PresentsJoinPanel { get; set; }

    [SupplyParameterFromForm(FormName = "admin-presentation")]
    public bool PresentsHighlight { get; set; }

    [SupplyParameterFromForm(FormName = "admin-presentation")]
    public bool PresentsResponses { get; set; }

    [SupplyParameterFromForm(FormName = "admin-presentation")]
    public bool PresentsOverview { get; set; }

    [SupplyParameterFromForm(FormName = "admin-presentation")]
    public bool PresentsNoteTree { get; set; }

    [SupplyParameterFromForm(FormName = "admin-guidance")]
    public string? ExpectedFeedback { get; set; }

    [SupplyParameterFromForm(FormName = "admin-guidance")]
    public string? SummarisingInstructions { get; set; }

    [SupplyParameterFromForm(FormName = "admin-guidance")]
    public string? SummaryLengthTarget { get; set; }

    [SupplyParameterFromForm(FormName = "admin-freeze")]
    public bool FreezeResponses { get; set; }

    /// <summary>Which summary-updates button was pressed: pause, resume, review or live.</summary>
    [SupplyParameterFromForm(FormName = "admin-summary-updates")]
    public string? SummaryUpdates { get; set; }

    /// <summary>Names the topic, so that opening another topic's page doesn't confirm this one's save.</summary>
    private string SavedKey =>
        $"admin-saved-{this.Code}";

    private bool IsLive =>
        mTopic?.SummaryPolicy == SummaryPolicy.Live;

    /// <summary>
    /// The page's address with no section. Forms post here, because a form that names no address
    /// keeps the section, and the browser would then scroll past the reason for a refused change.
    /// </summary>
    private string PageUrl =>
        $"/topics/{this.Code}/admin";

    /// <summary>Whether the live summary is closed to the summariser until the admin resumes updates.</summary>
    private bool IsPaused =>
        this.IsLive && mLiveSummary is { IsAgentEditable: false };

    /// <summary>The site's address with no trailing slash, for the commands an admin copies.</summary>
    private string SiteUrl =>
        this.Address.Resolve(string.Empty, this.Navigation.BaseUri).AbsoluteUri.TrimEnd('/');

    /// <summary>Why the presentation page cannot show responses, or null when it can.</summary>
    private string? PrivateReason =>
        mTopic!.AreResponsesPublic
            ? null
            : "Responses are not public. Switch on \"Show the raw responses beside the summary\" first.";

    private string? FreezeReason =>
        mResponseCount switch
        {
            0 => "Nobody has responded yet.",
            _ when mFrozenCount == mResponseCount => "Every response is already frozen.",
            _ => null,
        };

    private string? ThawReason =>
        mFrozenCount == 0 ? "No response is frozen." : null;

    private string? PauseReason =>
        (this.IsLive, mLiveSummary) switch
        {
            (false, _) => "With review on, the summariser only writes drafts, so there is nothing to pause.",
            (_, null) => "There is no live summary yet.",
            _ => null,
        };

    [SupplyParameterFromForm(FormName = "admin-settings")]
    public bool RecordsTiming { get; set; }

    protected override async Task OnInitializedAsync()
    {
        mSavedMessage = SavedMessage(this.TempData.Get(this.SavedKey) as string);

        mTopic = await this.Topics.FindByCodeAsync(this.Code);

        if (mTopic is null)
        {
            mCrumbs = [Breadcrumb.Home(), new Crumb { Text = "Not found" }];

            return;
        }

        mCrumbs =
        [
            Breadcrumb.Home(),
            Breadcrumb.Topic(mTopic.Code, mTopic.Title),
            new Crumb { Text = "Admin" },
        ];

        mIsAdmin = await this.Session.CanAdministerAsync(mTopic.Id);

        if (!mIsAdmin)
        {
            return;
        }

        await this.LoadDashboardAsync();
    }

    private async Task LoadDashboardAsync()
    {
        mRunnerSetup = RunnerSetup.For(mTopic!, this.SiteUrl, this.Address.IsConfigured);
        mResponseCount = await this.Topics.CountResponsesAsync(mTopic!.Id);
        mFrozenCount = await this.Topics.CountFrozenResponsesAsync(mTopic.Id);
        mSummaryCount = (await this.Summaries.ListAllAsync(mTopic.Id)).Count;
        mLiveSummary = await this.Summaries.FindLiveAsync(mTopic.Id);

        mCanChangeIdentityAndTiming = await this.Admin.CanChangeIdentityAndTimingAsync(mTopic);
        mFixedReason = mCanChangeIdentityAndTiming
            ? null
            : "This can't be changed. Responses have already been recorded.";
    }

    private async Task SignInAsync()
    {
        if (mTopic is null)
        {
            return;
        }

        if (string.IsNullOrEmpty(this.Password) || !this.Admin.CheckPassword(mTopic, this.Password))
        {
            mError = "That password does not match.";

            return;
        }

        this.Session.Grant(mTopic.Id);
        this.Navigation.NavigateTo(this.PageUrl);
    }

    private void SignOut()
    {
        if (mTopic is null)
        {
            return;
        }

        this.Session.Revoke(mTopic.Id);
        this.Navigation.NavigateTo($"/topics/{this.Code}");
    }

    private async Task CloseAsync()
    {
        await this.GuardedAsync(ResponsesSection, () => this.Admin.SetAcceptingResponsesAsync(mTopic!, false));
    }

    private async Task ReopenAsync()
    {
        await this.GuardedAsync(ResponsesSection, () => this.Admin.SetAcceptingResponsesAsync(mTopic!, true));
    }

    private async Task SetFrozenAsync()
    {
        await this.GuardedAsync(ResponsesSection, () => this.Admin.SetResponsesFrozenAsync(mTopic!, this.FreezeResponses));
    }

    private async Task SetSummaryUpdatesAsync()
    {
        await this.GuardedAsync(SummarySection, () => this.SummaryUpdates switch
        {
            "pause" or "resume" when mLiveSummary is { } live =>
                this.Admin.SetAgentEditableAsync(mTopic!, live.Id, this.SummaryUpdates == "resume"),
            "review" => this.Admin.SetSummaryPolicyAsync(mTopic!, SummaryPolicy.Reviewed),
            "live" => this.Admin.SetSummaryPolicyAsync(mTopic!, SummaryPolicy.Live),
            _ => Task.CompletedTask,
        });
    }

    private async Task SaveSettingsAsync()
    {
        // No identity is posted when the form had identity and timing disabled. The topic then keeps
        // its own values for both, so saving the other settings still works. When they were posted,
        // somebody may have responded since the form was loaded, and the service refuses a change.
        var offered = this.Identity is not null;

        await this.GuardedAsync(ResponsesSection, () => this.Admin.UpdateSettingsAsync(
            mTopic!,
            this.IsPubliclyListed,
            this.AreResponsesPublic,
            this.Identity ?? mTopic!.ResponseIdentity,
            offered ? this.RecordsTiming : mTopic!.RecordsTiming), saved: "settings");
    }

    private async Task SavePresentationAsync()
    {
        // A disabled checkbox posts nothing, the same as one that is not ticked.
        // So when the form had them disabled, the topic keeps its own choices about responses.
        await this.GuardedAsync(PresentingSection, () => this.Admin.UpdatePresentationAsync(
            mTopic!,
            new PresentationParts()
            {
                Overview = this.PresentsOverview,
                NoteTree = this.PresentsNoteTree,
                Responses = this.OffersResponses ? this.PresentsResponses : mTopic!.PresentsResponses,
                JoinPanel = this.PresentsJoinPanel,
                Highlight = this.OffersResponses ? this.PresentsHighlight : mTopic!.PresentsHighlight,
            }), saved: "presentation");
    }

    private async Task SaveGuidanceAsync()
    {
        await this.GuardedAsync(SummarySection, () => this.Admin.UpdateGuidanceAsync(
            mTopic!,
            this.ExpectedFeedback,
            this.SummarisingInstructions,
            this.SummaryLengthTarget), saved: "guidance");
    }

    private async Task RegenerateTokenAsync()
    {
        if (mTopic is null || !await this.Session.CanAdministerAsync(mTopic.Id))
        {
            return;
        }

        mNewToken = await this.Admin.RegenerateSummariserTokenAsync(mTopic);

        mPrompt = SummariserPrompt.For(mTopic, this.SiteUrl, mNewToken);

        // Stays on the page rather than redirecting, because the token is shown once.
        await this.LoadDashboardAsync();
    }

    /// <summary>
    /// Runs an admin's change, then reloads the page at the section that the change was made in.
    /// A refused change shows its reason at the top of the page instead.
    /// </summary>
    /// <param name="saved">What the reloaded page confirms, a value that <see cref="SavedMessage"/> knows. Null confirms nothing.</param>
    private async Task GuardedAsync(string section, Func<Task> action, string? saved = null)
    {
        if (mTopic is null || !await this.Session.CanAdministerAsync(mTopic.Id))
        {
            return;
        }

        try
        {
            await action();
        }
        catch (InvalidOperationException refused)
        {
            mError = refused.Message;

            return;
        }

        this.Live.Publish(mTopic.Id);

        if (saved is not null)
        {
            this.TempData[this.SavedKey] = saved;
        }

        this.Navigation.NavigateTo(this.SectionUrl(section));
    }

    private static string? SavedMessage(string? saved)
    {
        return saved switch
        {
            "settings" => "Settings saved.",
            "presentation" => "Presentation saved.",
            "guidance" => "Guidance saved.",
            _ => null,
        };
    }

    /// <summary>A link to one section. A bare fragment would resolve against the site's base address.</summary>
    private string SectionUrl(string section) =>
        $"{this.PageUrl}#{section}";
}

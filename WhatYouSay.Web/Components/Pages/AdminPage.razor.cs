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

    /// <summary>The section whose form was refused. The form still shows what was posted.</summary>
    private string? mRefusedSection;

    private string? mNewToken;

    private string? mPrompt;

    private string? mRunnerSetup;

    private bool mCanChangeIdentityAndTiming;

    private string? mFixedReason;

    private int mResponseCount;

    private int mSummaryCount;

    private Summary? mLiveSummary;

    private SettingsForm mSettings = default!;

    private string mLoadedSettings = string.Empty;

    private SummaryForm mSummary = default!;

    private string mLoadedSummary = string.Empty;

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

    /// <summary>The fingerprint of the stored settings when the posted form was loaded.</summary>
    [SupplyParameterFromForm(FormName = "admin-settings")]
    public string? LoadedSettings { get; set; }

    [SupplyParameterFromForm(FormName = "admin-settings")]
    public bool AcceptsResponses { get; set; }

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

    [SupplyParameterFromForm(FormName = "admin-summary")]
    public string? ExpectedFeedback { get; set; }

    [SupplyParameterFromForm(FormName = "admin-summary")]
    public string? SummarisingInstructions { get; set; }

    [SupplyParameterFromForm(FormName = "admin-summary")]
    public string? SummaryLengthTarget { get; set; }

    [SupplyParameterFromForm(FormName = "admin-summary")]
    public SummaryPolicy? Policy { get; set; }

    /// <summary>The fingerprint of the stored summary settings when the posted form was loaded.</summary>
    [SupplyParameterFromForm(FormName = "admin-summary")]
    public string? LoadedSummary { get; set; }

    [SupplyParameterFromForm(FormName = "admin-summary")]
    public bool PausesSummariser { get; set; }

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
        mSummaryCount = (await this.Summaries.ListAllAsync(mTopic.Id)).Count;
        mLiveSummary = await this.Summaries.FindLiveAsync(mTopic.Id);

        mCanChangeIdentityAndTiming = await this.Admin.CanChangeIdentityAndTimingAsync(mTopic);
        mFixedReason = mCanChangeIdentityAndTiming
            ? null
            : "This can't be changed. Responses have already been recorded.";

        mSettings = SettingsForm.From(mTopic);
        mLoadedSettings = mSettings.Fingerprint();
        mSummary = SummaryForm.From(mTopic, this.IsPaused);
        mLoadedSummary = mSummary.Fingerprint();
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

    private async Task SaveSettingsAsync()
    {
        // No identity is posted when the form had identity and timing disabled. The topic then keeps
        // its own values for both, so saving the other settings still works. When they were posted,
        // somebody may have responded since the form was loaded, and the service refuses a change.
        var offered = this.Identity is not null;

        var posted = new SettingsForm()
        {
            AcceptsResponses = this.AcceptsResponses,
            AreResponsesPublic = this.AreResponsesPublic,
            IsPubliclyListed = this.IsPubliclyListed,
            Identity = this.Identity ?? mTopic!.ResponseIdentity,
            RecordsTiming = offered ? this.RecordsTiming : mTopic!.RecordsTiming,
        };

        await this.GuardedAsync(
            ResponsesSection,
            async () =>
            {
                RequireCurrent(this.LoadedSettings, mLoadedSettings);

                await this.Admin.UpdateSettingsAsync(
                    mTopic!,
                    posted.IsPubliclyListed,
                    posted.AreResponsesPublic,
                    posted.Identity,
                    posted.RecordsTiming);

                // Last, because a refused save must not open or close the topic.
                await this.Admin.SetAcceptingResponsesAsync(mTopic!, posted.AcceptsResponses);
            },
            saved: "settings");

        if (mError is not null)
        {
            // Names and timing go back to the stored ones once they are fixed, since the form then disables them.
            mSettings = mCanChangeIdentityAndTiming
                ? posted
                : posted with { Identity = mTopic!.ResponseIdentity, RecordsTiming = mTopic.RecordsTiming };
        }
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

    private async Task SaveSummarySettingsAsync()
    {
        var posted = new SummaryForm()
        {
            Policy = this.Policy ?? mTopic!.SummaryPolicy,
            IsPaused = this.PausesSummariser,
            ExpectedFeedback = this.ExpectedFeedback,
            SummarisingInstructions = this.SummarisingInstructions,
            SummaryLengthTarget = this.SummaryLengthTarget,
        };

        await this.GuardedAsync(
            SummarySection,
            async () =>
            {
                RequireCurrent(this.LoadedSummary, mLoadedSummary);

                await this.Admin.UpdateSummarySettingsAsync(
                    mTopic!,
                    posted.Policy,
                    posted.IsPaused,
                    posted.ExpectedFeedback,
                    posted.SummarisingInstructions,
                    posted.SummaryLengthTarget);
            },
            saved: "summary");

        if (mError is not null)
        {
            mSummary = posted;
        }
    }

    /// <summary>
    /// Refuses a form whose settings have changed since the page was loaded. The form posts every
    /// setting in it, so saving would silently undo that change.
    /// </summary>
    private static void RequireCurrent(string? loaded, string stored)
    {
        if (loaded != stored)
        {
            throw new InvalidOperationException(
                "Someone changed these settings after you opened this page, so nothing was saved. "
                + "Open this page again to see their settings, or save again to replace them with yours.");
        }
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
            mRefusedSection = section;

            // The topic may have changed since this request loaded it.
            mTopic = await this.Topics.FindByCodeAsync(this.Code) ?? mTopic;
            await this.LoadDashboardAsync();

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
            "summary" => "Summary settings saved.",
            _ => null,
        };
    }

    /// <summary>A link to one section. A bare fragment would resolve against the site's base address.</summary>
    private string SectionUrl(string section) =>
        $"{this.PageUrl}#{section}";
}

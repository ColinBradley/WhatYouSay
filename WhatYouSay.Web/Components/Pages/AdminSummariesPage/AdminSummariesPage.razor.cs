using Microsoft.AspNetCore.Components;
using WhatYouSay.Data;
using WhatYouSay.Services;
using WhatYouSay.Web.Auth;
using WhatYouSay.Web.Components.Shared;
using WhatYouSay.Web.Live;

namespace WhatYouSay.Web.Components.Pages.AdminSummariesPage;

public partial class AdminSummariesPage
{
    private Topic? mTopic;

    private List<Summary> mSummaries = [];

    private IReadOnlyDictionary<Guid, int> mArchived = new Dictionary<Guid, int>();

    private IReadOnlyList<Crumb> mCrumbs = [];

    private string? mError;

    [Inject]
    private TopicService Topics { get; set; } = default!;

    [Inject]
    private SummaryService Summaries { get; set; } = default!;

    [Inject]
    private TopicAdminService Admin { get; set; } = default!;

    [Inject]
    private TopicLiveUpdates Live { get; set; } = default!;

    [Inject]
    private AdminSession Session { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Parameter]
    public string Code { get; set; } = string.Empty;

    [SupplyParameterFromForm]
    public string? Action { get; set; }

    protected override async Task OnInitializedAsync()
    {
        mTopic = await this.Topics.FindByCodeAsync(this.Code);

        if (mTopic is null)
        {
            mCrumbs = [Breadcrumb.Home(), new Crumb { Text = "Not found" }];

            return;
        }

        if (!await this.Session.CanAdministerAsync(mTopic.Id))
        {
            this.Navigation.NavigateTo($"/topics/{this.Code}/admin");

            return;
        }

        mCrumbs =
        [
            Breadcrumb.Home(),
            Breadcrumb.Topic(code: mTopic.Code, title: mTopic.Title),
            new Crumb { Text = "Admin", Href = $"/topics/{mTopic.Code}/admin" },
            new Crumb { Text = "Summaries" },
        ];

        await this.LoadAsync();
    }

    private async Task LoadAsync()
    {
        var versions = await this.Summaries.ListAllAsync(mTopic!.Id);

        mArchived = await this.Summaries.CountArchivedAsync(mTopic.Id);
        mSummaries = [];

        foreach (var version in versions)
        {
            mSummaries.Add(await this.Summaries.FindAsync(version.Id) ?? version);
        }
    }

    private string? MakeLiveReason(Summary summary)
    {
        if (summary.IsLive)
        {
            return "Already the live summary.";
        }

        return mTopic?.SummaryPolicy == SummaryPolicy.Live
            ? null
            : """Review is on, so there is no live summary. Choose "Publish updates live" on the admin page first.""";
    }

    /// <summary>What to ask before deleting a summary. Says so when readers would lose it.</summary>
    internal static string DeleteQuestion(Summary summary)
    {
        var question = summary.IsVisibleToPublic
            ? "Delete this summary? Readers can see it now."
            : "Delete this summary?";

        return $"{question} Its points, reactions and comments go too, and you cannot undo it.";
    }

    private async Task ActAsync()
    {
        if (mTopic is null
            || this.Action is null
            || !await this.Session.CanAdministerAsync(mTopic.Id))
        {
            return;
        }

        if (this.Action == "new")
        {
            var created = await this.Admin.CreateEmptySummaryAsync(mTopic);

            this.Live.Publish(mTopic.Id);

            this.Navigation.NavigateTo($"/topics/{this.Code}/admin/summaries/{created.Id}");

            return;
        }

        var parts = this.Action.Split(':');

        if (parts.Length != 2 || !Guid.TryParse(parts[0], out var summaryId))
        {
            return;
        }

        try
        {
            switch (parts[1])
            {
                case "live":
                    await this.Admin.MakeLiveAsync(mTopic, summaryId);
                    break;

                case "publish":
                    await this.Admin.SetSummaryVisibilityAsync(mTopic, summaryId, true);
                    break;

                case "unpublish":
                    await this.Admin.SetSummaryVisibilityAsync(mTopic, summaryId, false);
                    break;

                case "delete":
                    await this.Admin.DeleteSummaryAsync(mTopic, summaryId);
                    break;
            }
        }
        catch (SummaryGroundingException failure)
        {
            mError = failure.Message;
            await this.LoadAsync();

            return;
        }
        catch (InvalidOperationException failure)
        {
            mError = failure.Message;
            await this.LoadAsync();

            return;
        }

        this.Live.Publish(mTopic.Id);
        this.Navigation.NavigateTo($"/topics/{this.Code}/admin/summaries");
    }
}

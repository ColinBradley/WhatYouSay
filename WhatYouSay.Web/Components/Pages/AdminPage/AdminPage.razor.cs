using Microsoft.AspNetCore.Components;
using WhatYouSay.Data;
using WhatYouSay.Services;
using WhatYouSay.Web.Auth;
using WhatYouSay.Web.Components.Shared;

namespace WhatYouSay.Web.Components.Pages.AdminPage;

public partial class AdminPage
{
    private Topic? mTopic;

    private bool mIsAdmin;

    private string? mError;

    private int mResponseCount;

    private int mSummaryCount;

    private IReadOnlyList<Crumb> mCrumbs = [];

    [Inject]
    private TopicService Topics { get; set; } = default!;

    [Inject]
    private TopicAdminService Admin { get; set; } = default!;

    [Inject]
    private SummaryService Summaries { get; set; } = default!;

    [Inject]
    private AdminSession Session { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Parameter]
    public string Code { get; set; } = string.Empty;

    [SupplyParameterFromForm(FormName = "admin-signin")]
    public string? Password { get; set; }

    protected override async Task OnInitializedAsync()
    {
        mTopic = await this.Topics.FindByCodeAsync(this.Code);

        if (mTopic is null)
        {
            mCrumbs = [Breadcrumb.Home(), new Crumb { Text = "Not found" }];

            return;
        }

        mCrumbs =
        [
            Breadcrumb.Home(),
            Breadcrumb.Topic(code: mTopic.Code, title: mTopic.Title),
            new Crumb { Text = "Admin" },
        ];

        mIsAdmin = await this.Session.CanAdministerAsync(mTopic.Id);

        if (!mIsAdmin)
        {
            return;
        }

        mResponseCount = await this.Topics.CountResponsesAsync(mTopic.Id);
        mSummaryCount = (await this.Summaries.ListAllAsync(mTopic.Id)).Count;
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
        this.Navigation.NavigateTo($"/topics/{this.Code}/admin");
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
}

using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;
using WhatYouSay.Data;
using WhatYouSay.Services;
using WhatYouSay.Web.Auth;
using WhatYouSay.Web.Components.Shared;

namespace WhatYouSay.Web.Components.Pages;

public partial class CreateTopicPage
{
    private string? mError;

    private readonly IReadOnlyList<Crumb> mCrumbs =
        [Breadcrumb.Home(), new Crumb { Text = "New topic" }];

    [Inject]
    private TopicAdminService Admin { get; set; } = default!;

    [Inject]
    private AdminSession Session { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [SupplyParameterFromForm]
    public string? Title { get; set; }

    [SupplyParameterFromForm]
    public string? Prompt { get; set; }

    [SupplyParameterFromForm]
    public string? Password { get; set; }

    [SuppressMessage("Usage", "BL0008", Justification = "Absent form field must bind to default.")]
    [SupplyParameterFromForm]
    public ResponseIdentity Identity { get; set; } = ResponseIdentity.Required;

    [SuppressMessage("Usage", "BL0008", Justification = "Unchecked checkbox must bind to false.")]
    [SupplyParameterFromForm]
    public bool IsPubliclyListed { get; set; } = true;

    [SupplyParameterFromForm]
    public bool AreResponsesPublic { get; set; }

    private static string Explain(ResponseIdentity identity)
    {
        return identity switch
        {
            ResponseIdentity.Required => "Everyone has to give a name.",
            ResponseIdentity.Optional => "People can leave the name blank.",
            _ => "No name is asked for or stored.",
        };
    }

    private async Task CreateAsync()
    {
        if (string.IsNullOrWhiteSpace(this.Title)
            || string.IsNullOrWhiteSpace(this.Prompt)
            || string.IsNullOrWhiteSpace(this.Password))
        {
            mError = "A title, a question and an admin password are all needed.";

            return;
        }

        var created = await this.Admin.CreateAsync(
            this.Title,
            this.Prompt,
            this.Password,
            this.Identity,
            this.IsPubliclyListed,
            this.AreResponsesPublic);

        // The admin page then doesn't ask for the password that was just set.
        this.Session.Grant(created.Topic.Id);
        this.Navigation.NavigateTo($"/topics/{created.Topic.Code}");
    }
}

using Microsoft.AspNetCore.Components;
using WhatYouSay.Auth;
using WhatYouSay.Data;
using WhatYouSay.Services;
using WhatYouSay.Web.Auth;
using WhatYouSay.Web.Components.Shared;
using WhatYouSay.Web.Live;

namespace WhatYouSay.Web.Components.Pages.RespondPage;

public partial class RespondPage
{
    private const string NotYours =
        "That response is not one of yours on this topic, or it has been withdrawn.";

    private Topic? mTopic;

    private string mToken = string.Empty;

    /// <summary>The response the form is editing. Null when the form is for a first response.</summary>
    private Response? mEditing;

    /// <summary>Why the form's fields and buttons are disabled, or null when they are not.</summary>
    private string? mLockedReason;

    private string? mError;

    private IReadOnlyList<Crumb> mCrumbs = [];

    [Inject]
    private TopicService Topics { get; set; } = default!;

    [Inject]
    private ResponseService Responses { get; set; } = default!;

    [Inject]
    private TopicLiveUpdates Live { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Parameter]
    public string Code { get; set; } = string.Empty;

    [CascadingParameter]
    public HttpContext HttpContext { get; set; } = default!;

    [SupplyParameterFromForm]
    public string? Body { get; set; }

    [SupplyParameterFromForm]
    public string? Author { get; set; }

    [SupplyParameterFromForm]
    public string? Intent { get; set; }

    /// <summary>The response a save or withdrawal targets. Absent when adding a new one.</summary>
    [SupplyParameterFromForm]
    public Guid? ResponseId { get; set; }

    /// <summary>
    /// Whether the form holds a refused second response, which saving would put in place of
    /// <see cref="mEditing"/>. Posted with the form, so a save that is refused keeps it.
    /// </summary>
    [SupplyParameterFromForm]
    public bool IsReplacing { get; set; }

    [SupplyParameterFromQuery(Name = "saved")]
    public string? Saved { get; set; }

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
            new Crumb { Text = "Respond" },
        ];

        // Written on arrival, because the list below the form takes reactions before this
        // browser has responded. That list's circuit cannot write a cookie. The same token
        // owns this browser's response, so losing the cookie means losing the way to edit it.
        mToken = ResponderCookie.Read(this.HttpContext, mTopic.Id) ?? Secrets.NewToken();
        ResponderCookie.Write(this.HttpContext, mTopic.Id, mToken);

        var own = await this.Responses.FindOwnAsync(mTopic, mToken);

        if (HttpMethods.IsGet(this.HttpContext.Request.Method))
        {
            mEditing = own;
            this.Body = own?.Current.Body;
            this.Author = own?.Author;
        }
        else if (own?.Id == this.ResponseId)
        {
            // The post may come from a page that is out of date, about a response since withdrawn.
            // It must not change the response that took its place.
            mEditing = own;
        }

        this.IsReplacing &= mEditing is not null;

        mLockedReason = (mTopic.IsAcceptingResponses, mEditing) switch
        {
            (true, _) => null,
            (_, null) => "This topic is not taking new responses.",
            _ => "This topic has closed, so you can't edit your response. You can still withdraw it.",
        };
    }

    private async Task SubmitAsync()
    {
        if (mTopic is null)
        {
            return;
        }

        try
        {
            switch (this.Intent)
            {
                case "save":
                    await this.SaveAsync(mTopic);
                    break;

                case "withdraw":
                    await this.WithdrawAsync(mTopic);
                    break;

                default:
                    await this.AddAsync(mTopic);
                    break;
            }
        }
        catch (InvalidOperationException refused)
        {
            mError = refused.Message;
        }
    }

    private async Task AddAsync(Topic topic)
    {
        if (!this.Validate(topic))
        {
            return;
        }

        try
        {
            await this.Responses.SubmitAsync(topic, responderToken: mToken, body: this.Body!, author: this.Author);
        }
        catch (InvalidOperationException) when (topic.IsAcceptingResponses)
        {
            if (await this.Responses.FindOwnAsync(topic, mToken) is not { } existing)
            {
                throw;
            }

            if (!this.IsSameAs(existing))
            {
                mEditing = existing;
                this.IsReplacing = true;
                mError = "You have already responded to this topic. Your earlier response is below, and saving "
                    + "replaces it with this one.";

                return;
            }

            // Pressing Submit twice posts the same answer again. The first post stored it.
        }

        this.Reload(topic, "new");
    }

    /// <summary>Whether the form holds the same wording and name as <paramref name="response"/>.</summary>
    private bool IsSameAs(Response response)
    {
        return response.Current.Body == ResponseBody.Normalise(this.Body!)
            && (response.Author ?? string.Empty) == (this.Author?.Trim() ?? string.Empty);
    }

    private async Task SaveAsync(Topic topic)
    {
        if (mEditing is null)
        {
            mError = NotYours;

            return;
        }

        if (!this.Validate(topic))
        {
            return;
        }

        await this.Responses.EditAsync(topic, mEditing, this.Body!, this.Author);

        this.Reload(topic, "edited");
    }

    private async Task WithdrawAsync(Topic topic)
    {
        if (mEditing is null)
        {
            mError = NotYours;

            return;
        }

        await this.Responses.WithdrawAsync(topic, mEditing);

        this.Reload(topic, "withdrawn");
    }

    /// <summary>
    /// Publishes a saved change, then redirects to show its outcome. The outcome travels in the
    /// query string because the post redirects, which is what stops a refresh resubmitting it.
    /// </summary>
    private void Reload(Topic topic, string outcome)
    {
        this.Live.Publish(topic.Id);
        this.Navigation.NavigateTo($"/topics/{this.Code}/respond?saved={outcome}");
    }

    private bool Validate(Topic topic)
    {
        if (string.IsNullOrWhiteSpace(this.Body))
        {
            mError = "An answer is required.";

            return false;
        }

        if (topic.ResponseIdentity == ResponseIdentity.Required && string.IsNullOrWhiteSpace(this.Author))
        {
            mError = "This topic asks everyone to put their name to what they write.";

            return false;
        }

        mError = null;

        return true;
    }

    private string? SavedMessage()
    {
        return this.Saved switch
        {
            "new" => "Your answer is in. While this topic is open, you can come back here to change it.",
            "edited" => "Saved. This replaces what you wrote before.",
            "withdrawn" => "Withdrawn. That response and any quotes of it are gone from this topic, "
                + "though a summary written earlier may still reflect it.",
            _ => null,
        };
    }

    /// <summary>The form's heading, or null for a first response, where the page's title is enough.</summary>
    private string? FormHeading()
    {
        if (mEditing is null)
        {
            return null;
        }

        return mLockedReason is null ? "Edit your response" : "Your response";
    }

    private string NameLabel()
    {
        return mTopic!.ResponseIdentity == ResponseIdentity.Optional ? "Your name (optional)" : "Your name";
    }
}

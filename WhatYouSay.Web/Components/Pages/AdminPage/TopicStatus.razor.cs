using Microsoft.AspNetCore.Components;
using WhatYouSay.Services;
using WhatYouSay.Web.Live;

namespace WhatYouSay.Web.Components.Pages.AdminPage;

/// <summary>
/// Whether a topic is open, kept up to date. For a static page. An interactive component that
/// already loads the topic shows this itself.
/// </summary>
public partial class TopicStatus : IDisposable
{
    private IDisposable? mSubscription;

    /// <summary>Counts loads started, so that a load overtaken by a later one is dropped.</summary>
    private int mLoads;

    [Inject]
    private IServiceScopeFactory Scopes { get; set; } = default!;

    [Inject]
    private TopicLiveUpdates Live { get; set; } = default!;

    [Inject]
    private CircuitReconnection Connection { get; set; } = default!;

    [Parameter]
    [EditorRequired]
    public Guid TopicId { get; set; }

    [Parameter]
    [EditorRequired]
    public string Code { get; set; } = string.Empty;

    private bool IsOpen { get; set; }

    protected override async Task OnInitializedAsync()
    {
        // Before the first load, so a change landing mid-load is not missed.
        mSubscription = this.Live.Subscribe(this.TopicId, () => this.InvokeAsync(this.LoadAsync));
        this.Connection.Reconnected += this.OnReconnected;

        await this.LoadAsync();
    }

    public void Dispose()
    {
        mSubscription?.Dispose();
        this.Connection.Reconnected -= this.OnReconnected;
        GC.SuppressFinalize(this);
    }

    private void OnReconnected()
    {
        _ = this.InvokeAsync(this.LoadAsync);
    }

    private async Task LoadAsync()
    {
        var load = ++mLoads;

        await using var scope = this.Scopes.CreateAsyncScope();
        var topic = await scope.ServiceProvider.GetRequiredService<TopicService>().FindByCodeAsync(this.Code);

        if (load != mLoads)
        {
            return;
        }

        this.IsOpen = topic is { IsAcceptingResponses: true };
        this.StateHasChanged();
    }
}

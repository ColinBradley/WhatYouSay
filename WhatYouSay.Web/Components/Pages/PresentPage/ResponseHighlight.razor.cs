using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using WhatYouSay.Data;
using WhatYouSay.Services;
using WhatYouSay.Web.Components.Shared;

namespace WhatYouSay.Web.Components.Pages.PresentPage;

/// <summary>
/// One response at a time, chosen at random from those that the page's list is not showing.
/// Sits inside a <see cref="TopicFeed"/>.
/// </summary>
public partial class ResponseHighlight : IDisposable
{
    /// <summary>How fast a response is read. Subtitles use about 15 to 17 characters a second.</summary>
    private const int CharactersPerSecond = 15;

    private static readonly TimeSpan sShortestTurn = TimeSpan.FromSeconds(12);

    /// <summary>
    /// The longest a response stays. The page cuts a long response to the lines that fit,
    /// so a turn long enough for the whole text would be too long.
    /// </summary>
    private static readonly TimeSpan sLongestTurn = TimeSpan.FromSeconds(20);

    /// <summary>How soon to look again when there was nothing to highlight.</summary>
    private static readonly TimeSpan sEmptyTurn = TimeSpan.FromSeconds(5);

    private readonly HighlightRotation mRotation = new();

    private readonly CancellationTokenSource mStopping = new();

    private Guid? mCurrentId;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    [CascadingParameter]
    public TopicView View { get; set; } = default!;

    /// <summary>Read from the view each time, so an edit shows and a withdrawn response disappears.</summary>
    private Response? Current =>
        this.View.Responses.FirstOrDefault(response => response.Id == mCurrentId);

    private TimeSpan TurnLength
    {
        get
        {
            if (this.Current is not { } response)
            {
                return sEmptyTurn;
            }

            var seconds = sShortestTurn.TotalSeconds / 2
                + ((double)response.Current.Body.Length / CharactersPerSecond);

            return TimeSpan.FromSeconds(
                Math.Clamp(seconds, sShortestTurn.TotalSeconds, sLongestTurn.TotalSeconds));
        }
    }

    protected override void OnAfterRender(bool firstRender)
    {
        // Rotation starts here because this method does not run while prerendering.
        // A prerendered response would be swapped for another as soon as the circuit starts.
        if (firstRender)
        {
            _ = this.RotateAsync(mStopping.Token);
        }
    }

    public void Dispose()
    {
        mStopping.Cancel();
        mStopping.Dispose();
        GC.SuppressFinalize(this);
    }

    private async Task RotateAsync(CancellationToken stopping)
    {
        while (!stopping.IsCancellationRequested)
        {
            // Null when the browser could not say, which counts as nothing listed.
            var listed = await this.JS.TryInvokeModuleAsync<Guid[]>(
                module: "./Components/Pages/PresentPage/ResponseHighlight.razor.js",
                identifier: "listedResponses") ?? [];

            if (stopping.IsCancellationRequested)
            {
                return;
            }

            mCurrentId = mRotation.Next(
                responses: [.. this.View.Responses.Select(response => response.Id)],
                listed: listed,
                this.Current?.Id);

            this.StateHasChanged();

            await Task.Delay(this.TurnLength, stopping).ConfigureAwait(ConfigureAwaitOptions.ContinueOnCapturedContext | ConfigureAwaitOptions.SuppressThrowing);
        }
    }
}

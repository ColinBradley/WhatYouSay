using System.Diagnostics;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;
using WhatYouSay.Telemetry;
using WhatYouSay.Web.Telemetry;

namespace WhatYouSay.Web.Components.Shared;

public static class JSInteropExtensions
{
    /// <summary>
    /// Calls a browser function that the page can work without.
    /// A failure is recorded on the call's span instead of thrown,
    /// because an exception that escapes a component ends the circuit.
    /// </summary>
    /// <returns>
    /// False when the function threw, the browser did not answer in time, or the circuit had disconnected.
    /// </returns>
    public static async Task<bool> TryInvokeVoidAsync(this IJSRuntime js, string identifier, params object?[] args)
    {
        using var activity = WebTelemetry.Source.Start();

        return (await TryCallAsync<IJSVoidResult>(js, activity, identifier, args)).Succeeded;
    }

    /// <summary>
    /// Calls a browser function that the page can work without, and returns its result.
    /// Handles failures as <see cref="TryInvokeVoidAsync"/> does.
    /// </summary>
    /// <returns>
    /// The default of <typeparamref name="T"/> when the call failed, which is null for a reference type.
    /// </returns>
    public static async Task<T?> TryInvokeAsync<T>(this IJSRuntime js, string identifier, params object?[] args)
    {
        using var activity = WebTelemetry.Source.Start();

        return (await TryCallAsync<T>(js, activity, identifier, args)).Result;
    }

    private static async Task<(bool Succeeded, T? Result)> TryCallAsync<T>(
        IJSRuntime js,
        Activity? activity,
        string identifier,
        object?[] args
    )
    {
        activity?.SetTag("js.function", identifier);

        try
        {
            return (true, await js.InvokeAsync<T>(identifier, args));
        }
        catch (JSDisconnectedException)
        {
            // Leaving the page disconnects the circuit, so the span is not marked as failed.
            activity?.SetTag("js.disconnected", true);
        }
        catch (JSException failure)
        {
            activity.RecordFailure("js_error")?.AddException(failure);
        }
        catch (OperationCanceledException failure)
        {
            activity.RecordFailure("js_timeout")?.AddException(failure);
        }

        return (false, default);
    }
}

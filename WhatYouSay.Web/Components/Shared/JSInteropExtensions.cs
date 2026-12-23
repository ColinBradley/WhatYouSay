using System.Diagnostics;
using Microsoft.AspNetCore.Components;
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
    /// Handles failures as <see cref="TryInvokeVoidAsync(IJSRuntime, string, object?[])"/> does.
    /// </summary>
    /// <returns>
    /// The default of <typeparamref name="T"/> when the call failed, which is null for a reference type.
    /// </returns>
    public static async Task<T?> TryInvokeAsync<T>(this IJSRuntime js, string identifier, params object?[] args)
    {
        using var activity = WebTelemetry.Source.Start();

        return (await TryCallAsync<T>(js, activity, identifier, args)).Result;
    }

    /// <summary>
    /// Calls a function of a module, or of an object that the browser returned.
    /// Handles failures as <see cref="TryInvokeVoidAsync(IJSRuntime, string, object?[])"/> does.
    /// </summary>
    /// <returns>False when the call failed.</returns>
    public static async Task<bool> TryInvokeVoidAsync(this IJSObjectReference target, string identifier, params object?[] args)
    {
        using var activity = WebTelemetry.Source.Start();

        return (await TryCallAsync<IJSVoidResult>(target, activity, identifier, args)).Succeeded;
    }

    /// <summary>
    /// Calls a function of a module, or of an object that the browser returned, and returns its result.
    /// Handles failures as <see cref="TryInvokeVoidAsync(IJSRuntime, string, object?[])"/> does.
    /// </summary>
    /// <returns>
    /// The default of <typeparamref name="T"/> when the call failed, which is null for a reference type.
    /// </returns>
    public static async Task<T?> TryInvokeAsync<T>(this IJSObjectReference target, string identifier, params object?[] args)
    {
        using var activity = WebTelemetry.Source.Start();

        return (await TryCallAsync<T>(target, activity, identifier, args)).Result;
    }

    /// <summary>
    /// Loads a module and calls one of its functions.
    /// Handles failures as <see cref="TryInvokeVoidAsync(IJSRuntime, string, object?[])"/> does.
    /// </summary>
    /// <param name="module">The module's path under the site root, starting with "./".</param>
    /// <returns>False when the module did not load or the call failed.</returns>
    public static async Task<bool> TryInvokeModuleVoidAsync(this IJSRuntime js, string module, string identifier, params object?[] args)
    {
        if (await js.TryInvokeAsync<IJSObjectReference>("import", module) is not { } script)
        {
            return false;
        }

        var succeeded = await script.TryInvokeVoidAsync(identifier, args);

        await script.TryDisposeAsync();

        return succeeded;
    }

    /// <summary>
    /// Loads a module, calls one of its functions, and returns the function's result.
    /// Handles failures as <see cref="TryInvokeVoidAsync(IJSRuntime, string, object?[])"/> does.
    /// </summary>
    /// <param name="module">The module's path under the site root, starting with "./".</param>
    /// <returns>
    /// The default of <typeparamref name="T"/> when the module did not load or the call failed,
    /// which is null for a reference type.
    /// </returns>
    public static async Task<T?> TryInvokeModuleAsync<T>(this IJSRuntime js, string module, string identifier, params object?[] args)
    {
        if (await js.TryInvokeAsync<IJSObjectReference>("import", module) is not { } script)
        {
            return default;
        }

        var result = await script.TryInvokeAsync<T>(identifier, args);

        await script.TryDisposeAsync();

        return result;
    }

    /// <summary>
    /// Focuses an element. Does nothing when the element has gone from the page.
    /// Handles failures as <see cref="TryInvokeVoidAsync(IJSRuntime, string, object?[])"/> does.
    /// </summary>
    public static async Task TryFocusAsync(this ElementReference element)
    {
        using var activity = WebTelemetry.Source.Start();

        try
        {
            await element.FocusAsync();
        }
        catch (Exception failure) when (IsRecorded(activity, failure))
        {
        }
    }

    /// <summary>
    /// Lets the browser forget an object it returned.
    /// Handles failures as <see cref="TryInvokeVoidAsync(IJSRuntime, string, object?[])"/> does.
    /// </summary>
    public static async Task TryDisposeAsync(this IJSObjectReference target)
    {
        using var activity = WebTelemetry.Source.Start();

        try
        {
            await target.DisposeAsync();
        }
        catch (Exception failure) when (IsRecorded(activity, failure))
        {
        }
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
        catch (Exception failure) when (IsRecorded(activity, failure))
        {
            return (false, default);
        }
    }

    private static async Task<(bool Succeeded, T? Result)> TryCallAsync<T>(
        IJSObjectReference target,
        Activity? activity,
        string identifier,
        object?[] args
    )
    {
        activity?.SetTag("js.function", identifier);

        try
        {
            return (true, await target.InvokeAsync<T>(identifier, args));
        }
        catch (Exception failure) when (IsRecorded(activity, failure))
        {
            return (false, default);
        }
    }

    /// <summary>Records the ways a browser call is expected to fail. False for any other exception.</summary>
    private static bool IsRecorded(Activity? activity, Exception failure)
    {
        switch (failure)
        {
            case JSDisconnectedException:
                // Leaving the page disconnects the circuit, so the span is not marked as failed.
                activity?.SetTag("js.disconnected", true);
                return true;

            case JSException:
                activity.RecordFailure("js_error")?.AddException(failure);
                return true;

            case OperationCanceledException:
                activity.RecordFailure("js_timeout")?.AddException(failure);
                return true;

            default:
                return false;
        }
    }
}

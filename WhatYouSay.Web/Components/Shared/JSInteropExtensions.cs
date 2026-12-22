using Microsoft.JSInterop;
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

        activity?.SetTag("js.function", identifier);

        try
        {
            await js.InvokeVoidAsync(identifier, args);

            return true;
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

        return false;
    }
}

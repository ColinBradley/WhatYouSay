using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace WhatYouSay.Web.Components.Shared;

/// <summary>
/// A date and time in the reader's time zone, or only the time when the day is today.
/// Without JavaScript the text stays as the date and time in UTC, and says so.
/// </summary>
public partial class LocalTime
{
    [Parameter]
    [EditorRequired]
    public DateTimeOffset At { get; set; }

    /// <summary>To the minute, so the page's source reveals no more than its text does.</summary>
    private string MachineReadable =>
        this.At.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm'Z'", CultureInfo.InvariantCulture);

    private string UtcText =>
        this.At.UtcDateTime.ToString("d MMM yyyy HH:mm 'UTC'", CultureInfo.InvariantCulture);
}

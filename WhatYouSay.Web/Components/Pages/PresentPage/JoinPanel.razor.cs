using Microsoft.AspNetCore.Components;
using Net.Codecrete.QrCodeGenerator;

namespace WhatYouSay.Web.Components.Pages.PresentPage;

/// <summary>A QR code that takes a phone to the respond page, with space beside it for other content.</summary>
public partial class JoinPanel
{
    /// <summary>
    /// The clear margin round the code, in modules. Four is the quiet zone that the QR standard
    /// asks for.
    /// </summary>
    private const int QuietZone = 4;

    private string? mEncodedUrl;

    private string mPath = string.Empty;

    private int mSide;

    /// <summary>The respond page's absolute URL.</summary>
    [Parameter]
    [EditorRequired]
    public string Url { get; set; } = string.Empty;

    /// <summary>
    /// Whether to warn that no public address is configured, so <see cref="Url"/> is built on the
    /// address the browser used. Only an admin is shown the warning.
    /// </summary>
    [Parameter]
    public bool ShowsFallbackWarning { get; set; }

    /// <summary>Content for the space beside the QR code.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    protected override void OnParametersSet()
    {
        // Encoding is cheap, but every live reload sets parameters again.
        if (this.Url == mEncodedUrl)
        {
            return;
        }

        var code = QrCode.EncodeText(this.Url, QrCode.Ecc.Medium);

        mPath = code.ToGraphicsPath(QuietZone);
        mSide = code.Size + (2 * QuietZone);
        mEncodedUrl = this.Url;
    }
}

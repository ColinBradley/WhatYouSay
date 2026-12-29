using Microsoft.AspNetCore.Components;
using WhatYouSay.Data;
using WhatYouSay.Services;

namespace WhatYouSay.Web.Components.Pages.AdminSummaryEditPage;

public partial class SummaryEditToolbar
{
    private static readonly (NodeMove Move, string Glyph, string Label)[] Directions =
    [
        (NodeMove.Up, "↑", "Move up"),
        (NodeMove.Down, "↓", "Move down"),
        (NodeMove.Indent, "→", "Move under the point above"),
        (NodeMove.Outdent, "←", "Move out one level"),
    ];

    [CascadingParameter]
    public SummaryEditor Editor { get; set; } = default!;

    /// <summary>
    /// The picked node, passed rather than read off <see cref="Editor"/>. The cascade is
    /// <c>IsFixed</c>, so a component whose only input comes through it is never re-rendered;
    /// this is the parameter that changes when the pick does.
    /// </summary>
    [Parameter]
    public SummaryNode? Selected { get; set; }

    /// <summary>Whether the summary is read-only, passed for the same reason as <see cref="Selected"/>.</summary>
    [Parameter]
    public bool IsLocked { get; set; }

    private Task Move(NodeMove move)
    {
        return this.Selected is { } node ? this.Editor.MoveAsync(node.Id, move) : Task.CompletedTask;
    }

    /// <summary>Does nothing when the point went while its question was on screen.</summary>
    private Task Delete()
    {
        return this.Selected is { } node ? this.Editor.DeleteNodeAsync(node.Id) : Task.CompletedTask;
    }
}

using Microsoft.EntityFrameworkCore;
using WhatYouSay.Data;
using WhatYouSay.Telemetry;

namespace WhatYouSay.Services;

/// <summary>Which way a node moves. Up and down stay among siblings; the other two change depth.</summary>
public enum NodeMove
{
    Up,
    Down,
    Indent,
    Outdent,
}

/// <summary>
/// A human's edits to a draft or to the live summary, one operation at a time.
/// </summary>
/// <remarks>
/// Separate from <see cref="SummaryService"/> because the two have opposite shapes: an agent
/// replaces a whole tree and is validated as a whole, where a person nudges one node and
/// spends most of the edit with the tree in a state no agent would be allowed to submit.
/// </remarks>
public class SummaryEditService
{
    private readonly WhatYouSayContext mDb;

    public SummaryEditService(WhatYouSayContext db)
    {
        mDb = db;
    }

    /// <summary>The summary with its current tree, references and their responses.</summary>
    public async Task<Summary?> LoadAsync(
        Topic topic,
        Guid summaryId,
        CancellationToken cancellationToken = default
    )
    {
        using var activity = WhatYouSayTelemetry.Source.Start().SetTopic(topic);

        var summary = await SummaryService.WithCitations(mDb.Summaries)
            .AsSplitQuery()
            .FirstOrDefaultAsync(s => s.Id == summaryId && s.TopicId == topic.Id, cancellationToken);

        if (summary is not null)
        {
            SummaryTree.Assemble(summary);
        }

        return summary;
    }

    public async Task SetBodyAsync(
        Topic topic,
        Guid summaryId,
        string body,
        CancellationToken cancellationToken = default
    )
    {
        var summary = await this.RequireEditableAsync(topic, summaryId, cancellationToken);

        summary.Body = body.Trim();

        await this.SaveAsync(topic, summary, "body", cancellationToken);
    }

    public async Task SetTextAsync(
        Topic topic,
        Guid summaryId,
        int nodeId,
        string text,
        CancellationToken cancellationToken = default
    )
    {
        var summary = await this.RequireEditableAsync(topic, summaryId, cancellationToken);
        var node = Require(summary, nodeId);
        var trimmed = text.Trim();

        if (trimmed.Length == 0)
        {
            throw new InvalidOperationException(
                "A point has to say something.");
        }

        node.Text = trimmed;

        await this.SaveAsync(topic, summary, "text", cancellationToken);
    }

    /// <summary>Appends a node to the end of a sibling group, or to the roots when parentless.</summary>
    public async Task<int> AddNodeAsync(
        Topic topic,
        Guid summaryId,
        int? parentId,
        string text,
        CancellationToken cancellationToken = default
    )
    {
        var summary = await this.RequireEditableAsync(topic, summaryId, cancellationToken);

        if (parentId is { } id)
        {
            Require(summary, id);
        }

        var trimmed = text.Trim();

        var node = new SummaryNode()
        {
            SummaryId = summary.Id,
            ParentId = parentId,
            Text = trimmed.Length == 0 ? "New point" : trimmed,
            Ordinal = SummaryTree.Siblings(summary, parentId).Count,
        };

        // Added through the navigation alone. Adding to the DbSet as well would leave the
        // node in summary.Nodes twice once fixup runs, and every ordinal after it wrong.
        summary.Nodes.Add(node);

        await this.SaveAsync(topic, summary, "add", cancellationToken);

        return node.Id;
    }

    /// <summary>
    /// Takes the node's whole subtree with it, archived nodes under it included, along with
    /// every quote, reaction and comment on them.
    /// </summary>
    public async Task DeleteNodeAsync(
        Topic topic,
        Guid summaryId,
        int nodeId,
        CancellationToken cancellationToken = default
    )
    {
        var summary = await this.RequireEditableAsync(topic, summaryId, cancellationToken);
        var node = Require(summary, nodeId);
        var doomed = SummaryTree.Subtree(summary, node).ToList();

        // Removed explicitly rather than left to the self-referencing cascade, which only
        // fires for children EF happens to be tracking.
        mDb.SummaryNodes.RemoveRange(doomed);

        foreach (var gone in doomed)
        {
            summary.Nodes.Remove(gone);
        }

        SummaryTree.Renumber(SummaryTree.Siblings(summary, node.ParentId));

        await this.SaveAsync(topic, summary, "delete", cancellationToken);
    }

    /// <summary>Reorders or reparents a node. A move with nowhere to go does nothing.</summary>
    public async Task MoveAsync(
        Topic topic,
        Guid summaryId,
        int nodeId,
        NodeMove move,
        CancellationToken cancellationToken = default
    )
    {
        var summary = await this.RequireEditableAsync(topic, summaryId, cancellationToken);
        var node = Require(summary, nodeId);
        var siblings = SummaryTree.Siblings(summary, node.ParentId);
        var at = siblings.IndexOf(node);

        switch (move)
        {
            case NodeMove.Up when at > 0:
                (siblings[at - 1], siblings[at]) = (siblings[at], siblings[at - 1]);
                SummaryTree.Renumber(siblings);
                break;

            case NodeMove.Down when at < siblings.Count - 1:
                (siblings[at + 1], siblings[at]) = (siblings[at], siblings[at + 1]);
                SummaryTree.Renumber(siblings);
                break;

            case NodeMove.Indent when at > 0:
                var adopter = siblings[at - 1];
                node.ParentId = adopter.Id;
                node.Ordinal = SummaryTree.Siblings(summary, adopter.Id).Count;
                siblings.RemoveAt(at);
                SummaryTree.Renumber(siblings);
                break;

            case NodeMove.Outdent when node.ParentId is { } parentId:
                var parent = Require(summary, parentId);
                var uncles = SummaryTree.Siblings(summary, parent.ParentId);

                node.ParentId = parent.ParentId;
                siblings.RemoveAt(at);
                SummaryTree.Renumber(siblings);

                // Lands directly after what used to be its parent, which is where the eye
                // expects it after an outdent.
                uncles.Insert(uncles.IndexOf(parent) + 1, node);
                SummaryTree.Renumber(uncles);
                break;

            default:
                return;
        }

        SummaryTree.Assemble(summary);

        await this.SaveAsync(topic, summary, "move", cancellationToken);
    }

    /// <summary>
    /// Cites a span of a response's current revision. The quote is located rather than
    /// trusted, so a hand-typed one fails exactly as an agent's would.
    /// </summary>
    public async Task AddReferenceAsync(
        Topic topic,
        Guid summaryId,
        int nodeId,
        Guid responseId,
        string quote,
        CancellationToken cancellationToken = default
    )
    {
        var summary = await this.RequireEditableAsync(topic, summaryId, cancellationToken);
        var node = Require(summary, nodeId);

        var revision = await SummaryService.CurrentRevisions(mDb, topic)
            .FirstOrDefaultAsync(v => v.ResponseId == responseId, cancellationToken)
            ?? throw Reject(
                reason: "unknown_response",
                path: $"/nodes/{nodeId}/references/responseId",
                message: $"Response {responseId} is not a live response on this topic.");

        if (QuoteLocator.Locate(body: revision.Body, quote: quote) is not { } location)
        {
            var mismatch = QuoteLocator.Diagnose(body: revision.Body, quote: quote);

            throw new SummaryGroundingException(
                reason: "quote_not_found",
                message: mismatch.Nearest is null
                    ? $"That quote does not occur in the response. {mismatch.Detail}"
                    : $"""
                        That quote does not occur in the response. {mismatch.Detail} The response actually says: "{mismatch.Nearest}"
                        """,
                [
                    new GroundingFailure()
                    {
                        Path = $"/nodes/{nodeId}/references/quote",
                        Reason = "quote_not_found",
                        Message = "Quotes must be copied exactly from the response text.",
                        Nearest = mismatch.Nearest,
                        Detail = mismatch.Detail,
                    },
                ]);
        }

        var reference = new SummaryNodeReference()
        {
            NodeId = node.Id,
            ResponseId = revision.ResponseId,
            RevisionNumber = revision.Number,
            // The span found in Body, not what was typed: matching forgives presentation.
            Quote = revision.Body[location.StartIndex..location.EndIndex],
            StartIndex = location.StartIndex,
            EndIndex = location.EndIndex,
        };

        node.References.Add(reference);

        await this.SaveAsync(topic, summary, "cite", cancellationToken);
    }

    public async Task DeleteReferenceAsync(
        Topic topic,
        Guid summaryId,
        int referenceId,
        CancellationToken cancellationToken = default
    )
    {
        var summary = await this.RequireEditableAsync(topic, summaryId, cancellationToken);

        var reference = await mDb.References.FirstOrDefaultAsync(
            r => r.Id == referenceId && r.Node.SummaryId == summary.Id,
            cancellationToken);

        if (reference is null)
        {
            return;
        }

        mDb.References.Remove(reference);

        await this.SaveAsync(topic, summary, "uncite", cancellationToken);
    }

    private async Task SaveAsync(
        Topic topic,
        Summary summary,
        string kind,
        CancellationToken cancellationToken
    )
    {
        summary.UpdatedAt = DateTimeOffset.UtcNow;
        summary.Revision++;

        // A version an agent wrote stops being purely the agent's the moment a person
        // changes it, and the version list is where that shows.
        summary.CreatedBy = "human";

        try
        {
            await mDb.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InvalidOperationException(
                "The summary changed while this edit was being saved, so it was not saved. "
                + "Make the change again on the summary as it is now.");
        }

        WhatYouSayTelemetry.SummaryEdited(topic, kind);
    }

    /// <summary>
    /// Loads a summary that a person may edit: a draft, or the live summary.
    /// Any other published summary is read-only.
    /// </summary>
    private async Task<Summary> RequireEditableAsync(
        Topic topic,
        Guid summaryId,
        CancellationToken cancellationToken
    )
    {
        var summary = await this.LoadAsync(topic, summaryId, cancellationToken)
            ?? throw new InvalidOperationException($"No summary {summaryId} on this topic.");

        if (!summary.IsDraft && !summary.IsLive)
        {
            throw new InvalidOperationException(
                "This summary is published. Unpublish it before making changes, so nobody is "
                + "reading a version that is moving under them.");
        }

        return summary;
    }

    private static SummaryNode Require(Summary summary, int nodeId)
    {
        return summary.Nodes.FirstOrDefault(node => node.Id == nodeId)
            ?? throw new InvalidOperationException("That point is no longer on this summary.");
    }

    private static SummaryGroundingException Reject(string reason, string path, string message)
    {
        return new SummaryGroundingException(
            reason: reason,
            message: message,
            [new GroundingFailure() { Path = path, Reason = reason, Message = message }]);
    }
}

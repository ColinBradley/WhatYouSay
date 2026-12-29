using Microsoft.EntityFrameworkCore;
using WhatYouSay.Auth;
using WhatYouSay.Data;
using WhatYouSay.Data.Seed;
using WhatYouSay.Services;

namespace WhatYouSay.Tests;

[TestClass]
public class CommentServiceTests : DatabaseTest
{
    /// <summary>When the seeded response was submitted, on a topic that records timing.</summary>
    private static readonly DateTimeOffset sSubmitted = new(2026, 10, 1, 9, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public async Task A_comment_from_a_responder_carries_their_own_words_beside_it()
    {
        using var activity = TestTelemetry.Source.Start();

        var (topic, summary, node, token) = await this.SeededAsync();

        await this.Service().AddAsync(topic, node.Id, commenterToken: token, body: "That is not what I meant.", author: "Ash", this.Cancellation);

        var comment = (await this.Service().ListAsync(topic, summary.Id, null, false, this.Cancellation)).Single();

        Assert.AreEqual("That is not what I meant.", comment.Body);
        Assert.AreEqual("Ash", comment.Author);
        Assert.AreEqual("CI is slow and it costs me an hour a day.", comment.CommenterResponse?.Body);
    }

    [TestMethod]
    public async Task A_comment_from_someone_who_never_responded_has_no_words_beside_it()
    {
        using var activity = TestTelemetry.Source.Start();

        var (topic, summary, node, _) = await this.SeededAsync();

        await this.Service().AddAsync(
            topic, node.Id, commenterToken: Secrets.NewToken(), body: "Passing through.", author: "Sam", this.Cancellation);

        var comment = (await this.Service().ListAsync(topic, summary.Id, null, false, this.Cancellation)).Single();

        Assert.IsNull(comment.CommenterResponse);
        Assert.AreEqual("Sam", comment.Author);
    }

    [TestMethod]
    public async Task An_empty_comment_is_refused()
    {
        using var activity = TestTelemetry.Source.Start();

        var (topic, _, node, token) = await this.SeededAsync();

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => this.Service().AddAsync(topic, node.Id, commenterToken: token, body: "   ", author: null, this.Cancellation));
    }

    [TestMethod]
    public async Task A_hidden_comment_is_gone_for_everyone_but_its_author_and_the_admin()
    {
        using var activity = TestTelemetry.Source.Start();

        var (topic, summary, node, token) = await this.SeededAsync();
        var service = this.Service();

        var id = await service.AddAsync(topic, node.Id, commenterToken: token, body: "Never mind.", author: "Ash", this.Cancellation);

        await service.SetHiddenAsync(topic, id, token, hidden: true, asAdmin: false, this.Cancellation);

        Assert.IsEmpty(await service.ListAsync(topic, summary.Id, null, false, this.Cancellation));
        Assert.IsNotEmpty(await service.ListAsync(topic, summary.Id, token, false, this.Cancellation));
        Assert.IsNotEmpty(await service.ListAsync(topic, summary.Id, null, true, this.Cancellation));
    }

    [TestMethod]
    public async Task Somebody_else_cannot_hide_your_comment()
    {
        using var activity = TestTelemetry.Source.Start();

        var (topic, _, node, token) = await this.SeededAsync();
        var service = this.Service();

        var id = await service.AddAsync(topic, node.Id, commenterToken: token, body: "Stands.", author: null, this.Cancellation);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => service.SetHiddenAsync(topic, id, Secrets.NewToken(), hidden: true, asAdmin: false, this.Cancellation));
    }

    [TestMethod]
    public async Task Anonymous_untimed_topics_record_no_comment_names_or_times()
    {
        using var activity = TestTelemetry.Source.Start();

        var (topic, _, node, token) = await this.SeededAsync(ResponseIdentity.Anonymous, ResponseTiming.NotRecorded);

        await this.Service().AddAsync(topic, node.Id, commenterToken: token, body: "Said in confidence.", author: "Ash", this.Cancellation);

        var stored = await mDb.NodeComments.SingleAsync(this.Cancellation);

        Assert.IsNull(stored.Author);
        Assert.IsNull(stored.CreatedAt);
    }

    [TestMethod]
    public async Task Deleting_a_node_takes_its_comments_with_it()
    {
        using var activity = TestTelemetry.Source.Start();

        var (topic, _, node, token) = await this.SeededAsync();

        await this.Service().AddAsync(topic, node.Id, commenterToken: token, body: "Goes with it.", author: null, this.Cancellation);

        mDb.SummaryNodes.Remove(await mDb.SummaryNodes.SingleAsync(n => n.Id == node.Id, this.Cancellation));
        await mDb.SaveChangesAsync(this.Cancellation);

        Assert.AreEqual(0, await mDb.NodeComments.CountAsync(this.Cancellation));
    }

    [TestMethod]
    public async Task Each_comment_carries_its_authors_live_response_and_not_a_withdrawn_one()
    {
        using var activity = TestTelemetry.Source.Start();

        var (topic, summary, node, token) = await this.SeededAsync();
        var hash = Secrets.HashToken(token);
        var live = topic.Responses.Single();
        var withdrawn = Revised(NewResponse(topic, hash), "Never mind.", sSubmitted.AddHours(1));

        withdrawn.IsDeleted = true;
        mDb.Responses.Add(withdrawn);
        await mDb.SaveChangesAsync(this.Cancellation);

        var service = this.Service();

        await service.AddAsync(topic, node.Id, commenterToken: token, body: "Not quite.", author: "Ash", this.Cancellation);
        await service.AddAsync(topic, node.Id, commenterToken: token, body: "Also this.", author: "Ash", this.Cancellation);

        var comments = await service.ListAsync(topic, summary.Id, null, true, this.Cancellation);

        Assert.HasCount(2, comments);

        foreach (var comment in comments)
        {
            Assert.AreEqual(live.Id, comment.CommenterResponse?.ResponseId);
        }
    }

    [TestMethod]
    public async Task A_commenters_response_on_another_topic_is_not_beside_their_comment()
    {
        using var activity = TestTelemetry.Source.Start();

        var (topic, summary, node, token) = await this.SeededAsync();
        var (elsewhere, _, _, _) = await this.SeededAsync();

        mDb.Responses.Add(Revised(NewResponse(elsewhere, Secrets.HashToken(token)), "Said elsewhere."));
        await mDb.SaveChangesAsync(this.Cancellation);

        await this.Service().AddAsync(topic, node.Id, commenterToken: token, body: "Not quite.", author: null, this.Cancellation);

        var comment = (await this.Service().ListAsync(topic, summary.Id, null, false, this.Cancellation)).Single();

        Assert.AreEqual(topic.Responses.Single().Id, comment.CommenterResponse?.ResponseId);
    }

    [TestMethod]
    public async Task The_seeded_retro_has_comments_to_look_at()
    {
        using var activity = TestTelemetry.Source.Start();

        await SeedData.EnsureSeededAsync(mDb, this.Cancellation);

        var retro = await mDb.Topics
            .Include(t => t.Summaries)
            .SingleAsync(t => t.Code == "spr47ab", this.Cancellation);

        var comments = await this.Service().ListAsync(
            retro, retro.Summaries.Single().Id, null, false, this.Cancellation);

        // Without these the admin editor's comment panel never renders in development.
        Assert.IsNotEmpty(comments);
        Assert.IsTrue(comments.All(c => c.CommenterResponse is not null));
    }

    private CommentService Service()
    {
        return new CommentService(mDb);
    }

    private static Response NewResponse(Topic topic, string tokenHash)
    {
        return new Response()
        {
            Id = Guid.NewGuid(),
            TopicId = topic.Id,
            Author = "Ash",
            AuthTokenHash = tokenHash,
        };
    }

    private async Task<(Topic Topic, Summary Summary, SummaryNode Node, string Token)> SeededAsync(
        ResponseIdentity identity = ResponseIdentity.Required,
        ResponseTiming timing = ResponseTiming.Recorded
    )
    {
        var topic = NewTopic(identity, timing);
        topic.IsAcceptingResponses = false;

        var token = Secrets.NewToken();

        topic.Responses.Add(Revised(new Response()
        {
            Id = Guid.NewGuid(),
            Author = identity == ResponseIdentity.Anonymous ? null : "Ash",
            AuthTokenHash = Secrets.HashToken(token),
        }, "CI is slow and it costs me an hour a day.", topic.RecordsTiming ? sSubmitted : null));

        var summary = new Summary() { Body = "Overview", IsDraft = false, IsPublic = true };
        var node = new SummaryNode() { Text = "CI is slow" };

        summary.Nodes.Add(node);
        topic.Summaries.Add(summary);

        mDb.Topics.Add(topic);
        await mDb.SaveChangesAsync(this.Cancellation);

        return (topic, summary, node, token);
    }
}

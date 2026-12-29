using Microsoft.EntityFrameworkCore;
using WhatYouSay.Auth;
using WhatYouSay.Data;
using WhatYouSay.Services;

namespace WhatYouSay.Tests;

/// <summary>What a responder token owns: one live response on each topic.</summary>
[TestClass]
public class ResponseOwnershipTests : DatabaseTest
{
    [TestMethod]
    public async Task A_second_response_from_one_token_is_refused()
    {
        using var activity = TestTelemetry.Source.Start();

        var topic = await this.OpenTopicAsync();
        var token = Secrets.NewToken();
        var service = this.Service();

        await service.SubmitAsync(topic, responderToken: token, body: "CI is slow.", author: "Anna", this.Cancellation);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => service.SubmitAsync(topic, responderToken: token, body: "Reviews take a day.", author: "Anna", this.Cancellation));

        var own = await service.FindOwnAsync(topic, token, this.Cancellation);

        Assert.AreEqual("CI is slow.", own?.Current.Body);
        Assert.HasCount(1, await service.ListAsync(topic, this.Cancellation));
    }

    [TestMethod]
    public async Task The_limit_is_per_token_and_per_topic()
    {
        using var activity = TestTelemetry.Source.Start();

        var topic = await this.OpenTopicAsync();
        var other = await this.OpenTopicAsync();
        var token = Secrets.NewToken();
        var service = this.Service();

        await service.SubmitAsync(topic, responderToken: token, body: "CI is slow.", author: "Anna", this.Cancellation);
        await service.SubmitAsync(topic, responderToken: Secrets.NewToken(), body: "Reviews take a day.", author: "Tom", this.Cancellation);
        await service.SubmitAsync(other, responderToken: token, body: "Pairing worked.", author: "Anna", this.Cancellation);

        Assert.HasCount(2, await service.ListAsync(topic, this.Cancellation));
        Assert.HasCount(1, await service.ListAsync(other, this.Cancellation));
    }

    [TestMethod]
    public async Task The_database_refuses_a_second_live_response_too()
    {
        using var activity = TestTelemetry.Source.Start();

        var topic = await this.OpenTopicAsync();
        var hash = Secrets.HashToken(Secrets.NewToken());

        for (var i = 0; i < 2; i++)
        {
            var response = new Response() { Id = Guid.NewGuid(), TopicId = topic.Id, AuthTokenHash = hash };

            mDb.Responses.Add(Revised(response, "CI is slow."));
        }

        await Assert.ThrowsExactlyAsync<DbUpdateException>(() => mDb.SaveChangesAsync(this.Cancellation));
    }

    [TestMethod]
    public async Task Withdrawing_the_response_keeps_the_tokens_reactions_and_lets_it_post_again()
    {
        using var activity = TestTelemetry.Source.Start();

        var topic = await this.OpenTopicAsync();
        var token = Secrets.NewToken();
        var response = await this.Service().SubmitAsync(topic, responderToken: token, body: "CI is slow.", author: "Anna", this.Cancellation);
        var summary = new Summary() { Body = "Overview", IsDraft = false, IsPublic = true };
        var node = new SummaryNode() { Text = "CI is slow" };

        summary.Nodes.Add(node);
        topic.Summaries.Add(summary);
        await mDb.SaveChangesAsync(this.Cancellation);

        var reactions = new ReactionService(mDb);
        var service = this.Service();

        await reactions.ToggleAsync(topic, node.Id, token, ReactionKind.Agree, this.Cancellation);
        await service.WithdrawAsync(topic, response, this.Cancellation);
        await service.SubmitAsync(topic, responderToken: token, body: "One more thing.", author: "Anna", this.Cancellation);

        var tally = (await reactions.TallyAsync(summary.Id, token, this.Cancellation))[node.Id];

        Assert.Contains(ReactionKind.Agree, tally.Mine);

        var own = await service.FindOwnAsync(topic, token, this.Cancellation);

        Assert.AreEqual("One more thing.", own?.Current.Body);
    }

    [TestMethod]
    public async Task A_token_finds_neither_someone_elses_response_nor_its_own_on_another_topic()
    {
        using var activity = TestTelemetry.Source.Start();

        var topic = await this.OpenTopicAsync();
        var other = await this.OpenTopicAsync();
        var token = Secrets.NewToken();
        var service = this.Service();

        await service.SubmitAsync(topic, responderToken: token, body: "CI is slow.", author: "Anna", this.Cancellation);

        Assert.IsNull(await service.FindOwnAsync(topic, Secrets.NewToken(), this.Cancellation));
        Assert.IsNull(await service.FindOwnAsync(other, token, this.Cancellation));
    }

    private ResponseService Service()
    {
        return new ResponseService(mDb);
    }

    private async Task<Topic> OpenTopicAsync()
    {
        var topic = NewTopic(ResponseIdentity.Optional);

        mDb.Topics.Add(topic);
        await mDb.SaveChangesAsync(this.Cancellation);

        return topic;
    }
}

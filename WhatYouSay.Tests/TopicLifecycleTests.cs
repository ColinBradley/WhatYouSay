using Microsoft.EntityFrameworkCore;
using WhatYouSay.Auth;
using WhatYouSay.Data;
using WhatYouSay.Services;

namespace WhatYouSay.Tests;

[TestClass]
public class TopicLifecycleTests : DatabaseTest
{
    [TestMethod]
    public async Task Closing_stops_edits_until_the_topic_reopens()
    {
        using var activity = TestTelemetry.Source.Start();

        var (topic, token) = await this.OpenTopicAsync();
        var responses = new ResponseService(mDb);
        var own = (await responses.FindOwnAsync(topic, token, this.Cancellation))!;
        var original = own.Current.Body;

        await this.SetAcceptingAsync(topic, false);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => responses.EditAsync(topic, own, body: "Rewritten", author: "Anna", this.Cancellation));

        Assert.AreEqual(original, own.Current.Body);

        await this.SetAcceptingAsync(topic, true);
        await responses.EditAsync(topic, own, body: "Rewritten", author: "Anna", this.Cancellation);

        Assert.AreEqual("Rewritten", own.Current.Body);
    }

    [TestMethod]
    public async Task A_closed_topic_still_lets_people_withdraw_what_they_wrote()
    {
        using var activity = TestTelemetry.Source.Start();

        var (topic, token) = await this.OpenTopicAsync();
        var responses = new ResponseService(mDb);

        await this.SetAcceptingAsync(topic, false);

        var own = (await responses.FindOwnAsync(topic, token, this.Cancellation))!;

        await responses.WithdrawAsync(topic, own, this.Cancellation);

        Assert.IsTrue(own.IsDeleted);
    }

    [TestMethod]
    public async Task Reopening_is_allowed_even_once_a_summary_exists()
    {
        using var activity = TestTelemetry.Source.Start();

        var (topic, _) = await this.OpenTopicAsync();

        topic.Summaries.Add(new Summary { Body = "overview", CreatedBy = "agent" });
        await mDb.SaveChangesAsync(this.Cancellation);

        await this.SetAcceptingAsync(topic, false);
        await this.SetAcceptingAsync(topic, true);

        Assert.IsTrue(topic.IsAcceptingResponses);
    }

    [TestMethod]
    public async Task Identity_is_changeable_until_somebody_has_answered_under_it()
    {
        using var activity = TestTelemetry.Source.Start();

        var topic = NewTopic(ResponseIdentity.Required);

        mDb.Topics.Add(topic);
        await mDb.SaveChangesAsync(this.Cancellation);

        await this.Admin().UpdateSettingsAsync(
            topic,
            isAcceptingResponses: true,
            isPubliclyListed: false,
            areResponsesPublic: false,
            identity: ResponseIdentity.Anonymous,
            recordsTiming: true,
            this.Cancellation);

        Assert.AreEqual(ResponseIdentity.Anonymous, topic.ResponseIdentity);

        await new ResponseService(mDb).SubmitAsync(topic, responderToken: Secrets.NewToken(), body: "Said in confidence", author: null, this.Cancellation);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => this.Admin().UpdateSettingsAsync(
                topic,
                isAcceptingResponses: true,
                isPubliclyListed: false,
                areResponsesPublic: false,
                identity: ResponseIdentity.Required,
                recordsTiming: true,
                this.Cancellation));

        Assert.AreEqual(ResponseIdentity.Anonymous, topic.ResponseIdentity);
    }

    [TestMethod]
    public void A_summary_is_hidden_from_the_public_until_blessed_and_published()
    {
        using var activity = TestTelemetry.Source.Start();

        var draft = new Summary { Body = "overview", IsDraft = true, IsPublic = true };
        var privateFinal = new Summary { Body = "overview", IsDraft = false, IsPublic = false };
        var published = new Summary { Body = "overview", IsDraft = false, IsPublic = true };

        Assert.IsFalse(draft.IsVisibleToPublic);
        Assert.IsFalse(privateFinal.IsVisibleToPublic);
        Assert.IsTrue(published.IsVisibleToPublic);
    }

    private TopicAdminService Admin()
    {
        return new TopicAdminService(mDb);
    }

    private async Task<(Topic Topic, string Token)> OpenTopicAsync()
    {
        var topic = NewTopic(ResponseIdentity.Required);
        var token = Secrets.NewToken();

        topic.Responses.Add(Revised(new Response()
        {
            Id = Guid.NewGuid(),
            Author = "Anna",
            AuthTokenHash = Secrets.HashToken(token),
        }, "CI is slow"));

        mDb.Topics.Add(topic);
        await mDb.SaveChangesAsync(this.Cancellation);

        return (topic, token);
    }
}

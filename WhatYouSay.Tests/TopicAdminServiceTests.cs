using Microsoft.EntityFrameworkCore;
using WhatYouSay.Auth;
using WhatYouSay.Data;
using WhatYouSay.Services;

namespace WhatYouSay.Tests;

[TestClass]
public class TopicAdminServiceTests : DatabaseTest
{
    [TestMethod]
    public async Task Creating_a_topic_returns_the_summariser_token_once_and_stores_only_its_hash()
    {
        using var activity = TestTelemetry.Source.Start();

        var created = await this.Service().CreateAsync(
            title: "Sprint 48 retro", prompt: "How did it go?", adminPassword: "hunter2",
            ResponseIdentity.Required, isPubliclyListed: true, areResponsesPublic: false, this.Cancellation);

        var stored = await mDb.Topics.SingleAsync(this.Cancellation);

        Assert.AreEqual(Secrets.HashToken(created.SummariserToken), stored.SummariserTokenHash);
        Assert.AreNotEqual(created.SummariserToken, stored.SummariserTokenHash);
        Assert.IsTrue(stored.IsAcceptingResponses);
    }

    [TestMethod]
    public async Task The_admin_password_is_hashed_not_stored()
    {
        using var activity = TestTelemetry.Source.Start();

        var service = this.Service();
        var created = await service.CreateAsync(
            title: "Retro", prompt: "How did it go?", adminPassword: "hunter2",
            ResponseIdentity.Required, isPubliclyListed: false, areResponsesPublic: false, this.Cancellation);

        Assert.IsFalse(created.Topic.AdminPasswordHash.Contains("hunter2", StringComparison.Ordinal));
        Assert.IsTrue(service.CheckPassword(created.Topic, "hunter2"));
        Assert.IsFalse(service.CheckPassword(created.Topic, "Hunter2"));
    }

    [TestMethod]
    public async Task Topic_codes_are_unique()
    {
        using var activity = TestTelemetry.Source.Start();

        var service = this.Service();
        var codes = new HashSet<string>();

        for (var i = 0; i < 20; i++)
        {
            var created = await service.CreateAsync(
                title: $"Topic {i}", prompt: "Prompt", adminPassword: "pw",
                ResponseIdentity.Optional, isPubliclyListed: false, areResponsesPublic: false, this.Cancellation
            );

            Assert.IsTrue(codes.Add(created.Topic.Code));
        }
    }

    [TestMethod]
    public async Task Regenerating_the_summariser_token_invalidates_the_old_one()
    {
        using var activity = TestTelemetry.Source.Start();

        var service = this.Service();
        var created = await service.CreateAsync(
            title: "Retro", prompt: "Prompt", adminPassword: "pw", ResponseIdentity.Required, isPubliclyListed: false, areResponsesPublic: false, this.Cancellation);

        var replacement = await service.RegenerateSummariserTokenAsync(created.Topic, this.Cancellation);

        Assert.AreNotEqual(created.SummariserToken, replacement);
        Assert.AreEqual(Secrets.HashToken(replacement), created.Topic.SummariserTokenHash);
    }

    [TestMethod]
    public async Task Settings_can_choose_any_identity_before_anyone_responds()
    {
        using var activity = TestTelemetry.Source.Start();

        var service = this.Service();
        var created = await service.CreateAsync(
            title: "Retro", prompt: "Prompt", adminPassword: "pw", ResponseIdentity.Required, isPubliclyListed: false, areResponsesPublic: false, this.Cancellation);

        var topic = created.Topic;

        foreach (var identity in new[] { ResponseIdentity.Optional, ResponseIdentity.Anonymous, ResponseIdentity.Required })
        {
            await service.UpdateSettingsAsync(
                topic,
                isAcceptingResponses: true,
                isPubliclyListed: true,
                areResponsesPublic: false,
                identity: identity,
                recordsTiming: true,
                this.Cancellation);
            Assert.AreEqual(identity, topic.ResponseIdentity);
        }
    }

    [TestMethod]
    public async Task Required_and_optional_names_cannot_swap_after_a_response()
    {
        using var activity = TestTelemetry.Source.Start();

        var service = this.Service();
        var created = await service.CreateAsync(
            title: "Retro", prompt: "Prompt", adminPassword: "pw", ResponseIdentity.Optional, isPubliclyListed: false, areResponsesPublic: false, this.Cancellation);

        var topic = created.Topic;

        await new ResponseService(mDb).SubmitAsync(topic, responderToken: Secrets.NewToken(), body: "CI is slow", author: null, this.Cancellation);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => service.UpdateSettingsAsync(
                topic,
                isAcceptingResponses: true,
                isPubliclyListed: true,
                areResponsesPublic: true,
                identity: ResponseIdentity.Required,
                recordsTiming: true,
                this.Cancellation));

        // A refused save changes none of the settings.
        Assert.AreEqual(ResponseIdentity.Optional, topic.ResponseIdentity);
        Assert.IsFalse(topic.IsPubliclyListed);
        Assert.IsFalse(topic.AreResponsesPublic);
    }

    [TestMethod]
    public async Task A_topic_can_be_closed_and_reopened_freely()
    {
        using var activity = TestTelemetry.Source.Start();

        var service = this.Service();
        var created = await service.CreateAsync(
            title: "Retro", prompt: "Prompt", adminPassword: "pw", ResponseIdentity.Required, isPubliclyListed: false, areResponsesPublic: false, this.Cancellation);

        var topic = created.Topic;

        await this.SetAcceptingAsync(topic, false);
        Assert.IsFalse(topic.IsAcceptingResponses);

        await this.SetAcceptingAsync(topic, true);
        Assert.IsTrue(topic.IsAcceptingResponses);

        await this.SetAcceptingAsync(topic, false);
        topic.Summaries.Add(new Summary { Body = "Overview" });
        await mDb.SaveChangesAsync(this.Cancellation);

        // A quote names the revision it was taken from, so asking for more input threatens none.
        await this.SetAcceptingAsync(topic, true);

        Assert.IsTrue(topic.IsAcceptingResponses);
    }

    [TestMethod]
    public async Task Deleting_a_response_hides_it_without_removing_the_row()
    {
        using var activity = TestTelemetry.Source.Start();

        var service = this.Service();
        var created = await service.CreateAsync(
            title: "Retro", prompt: "Prompt", adminPassword: "pw", ResponseIdentity.Required, isPubliclyListed: false, areResponsesPublic: false, this.Cancellation
        );

        var response = Revised(new Response()
        {
            Id = Guid.NewGuid(),
            TopicId = created.Topic.Id,
            AuthTokenHash = "hash",
        }, "Something");

        mDb.Responses.Add(response);
        await mDb.SaveChangesAsync(this.Cancellation);

        await service.DeleteResponseAsync(created.Topic, response.Id, this.Cancellation);

        Assert.AreEqual(1, await mDb.Responses.CountAsync(this.Cancellation));
        Assert.IsTrue((await mDb.Responses.SingleAsync(this.Cancellation)).IsDeleted);
    }

    [TestMethod]
    public async Task A_response_on_another_topic_cannot_be_deleted()
    {
        using var activity = TestTelemetry.Source.Start();

        var service = this.Service();
        var mine = await service.CreateAsync(
            title: "Mine", prompt: "Prompt", adminPassword: "pw", ResponseIdentity.Required, isPubliclyListed: false, areResponsesPublic: false, this.Cancellation
        );
        var theirs = await service.CreateAsync(
            title: "Theirs", prompt: "Prompt", adminPassword: "pw", ResponseIdentity.Required, isPubliclyListed: false, areResponsesPublic: false, this.Cancellation
        );

        var response = Revised(new Response()
        {
            Id = Guid.NewGuid(),
            TopicId = theirs.Topic.Id,
            AuthTokenHash = "hash",
        }, "Something");

        mDb.Responses.Add(response);
        await mDb.SaveChangesAsync(this.Cancellation);

        await service.DeleteResponseAsync(mine.Topic, response.Id, this.Cancellation);

        Assert.IsFalse((await mDb.Responses.SingleAsync(this.Cancellation)).IsDeleted);
    }

    [TestMethod]
    public async Task Publishing_a_summary_makes_it_visible()
    {
        using var activity = TestTelemetry.Source.Start();

        var service = this.Service();
        var created = await service.CreateAsync(
            title: "Retro", prompt: "Prompt", adminPassword: "pw", ResponseIdentity.Required, isPubliclyListed: false, areResponsesPublic: false, this.Cancellation);

        var summary = new Summary { Body = "Overview" };
        created.Topic.Summaries.Add(summary);
        await mDb.SaveChangesAsync(this.Cancellation);

        Assert.IsFalse(summary.IsVisibleToPublic);

        await service.SetSummaryVisibilityAsync(
            created.Topic, summary.Id, published: true, this.Cancellation
        );

        Assert.IsTrue(summary.IsVisibleToPublic);
    }

    [TestMethod]
    public async Task A_new_topic_presents_every_part_until_the_admin_chooses()
    {
        using var activity = TestTelemetry.Source.Start();

        var service = this.Service();
        var created = await service.CreateAsync(
            title: "Retro", prompt: "Prompt", adminPassword: "pw", ResponseIdentity.Required, isPubliclyListed: false, areResponsesPublic: false, this.Cancellation);

        Assert.IsTrue(created.Topic.PresentsOverview);
        Assert.IsTrue(created.Topic.PresentsNoteTree);
        Assert.IsTrue(created.Topic.PresentsResponses);
        Assert.IsTrue(created.Topic.PresentsJoinPanel);
        Assert.IsTrue(created.Topic.PresentsHighlight);

        await service.UpdatePresentationAsync(
            created.Topic,
            new PresentationParts()
            {
                Overview = false,
                NoteTree = true,
                Responses = false,
                JoinPanel = true,
                Highlight = false,
            },
            this.Cancellation);

        mDb.ChangeTracker.Clear();

        var stored = await mDb.Topics.SingleAsync(this.Cancellation);

        Assert.IsFalse(stored.PresentsOverview);
        Assert.IsTrue(stored.PresentsNoteTree);
        Assert.IsFalse(stored.PresentsResponses);
        Assert.IsTrue(stored.PresentsJoinPanel);
        Assert.IsFalse(stored.PresentsHighlight);
        Assert.AreEqual(1, stored.InputRevision, "The summariser reads none of these.");
    }

    private TopicAdminService Service()
    {
        return new TopicAdminService(mDb);
    }
}

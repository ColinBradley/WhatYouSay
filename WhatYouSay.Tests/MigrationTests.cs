using Microsoft.EntityFrameworkCore;
using WhatYouSay.Data;

namespace WhatYouSay.Tests;

[TestClass]
public class MigrationTests : DatabaseTest
{
    private const string CountTriggers = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'trigger'";

    [TestMethod]
    public async Task Reverting_the_presentation_parts_keeps_the_topics_and_the_triggers()
    {
        using var activity = TestTelemetry.Source.Start();

        mDb.Topics.Add(NewTopic(ResponseIdentity.Required));
        await mDb.SaveChangesAsync(this.Cancellation);

        var triggers = await this.ScalarAsync(CountTriggers);

        await mDb.Database.MigrateAsync("20261025151506_InputRevisions", this.Cancellation);

        Assert.AreEqual("1", await this.ScalarAsync("SELECT COUNT(*) FROM Topics"));
        Assert.AreEqual(triggers, await this.ScalarAsync(CountTriggers));
        Assert.AreEqual(
            "0",
            await this.ScalarAsync("SELECT COUNT(*) FROM pragma_table_info('Topics') WHERE name LIKE 'Presents%'"));

        await mDb.Database.MigrateAsync(this.Cancellation);

        Assert.AreEqual("1", await this.ScalarAsync("SELECT COUNT(*) FROM Topics WHERE PresentsHighlight = 1"));
        Assert.AreEqual(triggers, await this.ScalarAsync(CountTriggers));
    }

    [TestMethod]
    public async Task Removing_freezing_keeps_the_responses_and_the_triggers()
    {
        using var activity = TestTelemetry.Source.Start();

        var triggers = await this.ScalarAsync(CountTriggers);

        await mDb.Database.MigrateAsync("20261222120648_PresentationParts", this.Cancellation);

        Assert.AreEqual(triggers, await this.ScalarAsync(CountTriggers));

        await mDb.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO "Topics" ("Id", "Code", "Title", "Description", "AdminPasswordHash", "SummariserTokenHash", "IsPubliclyListed", "IsAcceptingResponses", "AreResponsesPublic", "ResponseIdentity", "CreatedAt")
            VALUES ('A', 'code123', 'T', 'D', 'h', 'th', 0, 1, 0, 'Required', '2026-01-01T09:00:00.0000000+00:00');
            INSERT INTO "Responses" ("Id", "TopicId", "Author", "AuthTokenHash", "IsFrozen", "IsDeleted", "RevisionNumber")
            VALUES ('B', 'A', 'Anna', 'a', 1, 0, 1);
            """,
            this.Cancellation);

        await mDb.Database.MigrateAsync(this.Cancellation);

        Assert.AreEqual("1", await this.ScalarAsync("SELECT COUNT(*) FROM Responses WHERE Author = 'Anna'"));
        Assert.AreEqual(
            "0",
            await this.ScalarAsync("SELECT COUNT(*) FROM pragma_table_info('Responses') WHERE name = 'IsFrozen'"));
        Assert.AreEqual(triggers, await this.ScalarAsync(CountTriggers));
    }

    [TestMethod]
    public async Task Limiting_responders_to_one_response_withdraws_all_but_the_latest()
    {
        using var activity = TestTelemetry.Source.Start();

        await mDb.Database.MigrateAsync("20261228151359_RemoveFreezing", this.Cancellation);

        await mDb.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO "Topics" ("Id", "Code", "Title", "Description", "AdminPasswordHash", "SummariserTokenHash", "IsPubliclyListed", "IsAcceptingResponses", "AreResponsesPublic", "ResponseIdentity", "CreatedAt")
            VALUES ('A', 'code123', 'T', 'D', 'h', 'th', 0, 1, 0, 'Required', '2026-01-01T09:00:00.0000000+00:00');
            INSERT INTO "Responses" ("Id", "TopicId", "Author", "AuthTokenHash", "IsDeleted", "RevisionNumber")
            VALUES ('B', 'A', 'Anna', 'a', 0, 1), ('C', 'A', 'Tom', 't', 0, 1), ('D', 'A', 'Anna', 'a', 0, 1);
            """,
            this.Cancellation);

        await mDb.Database.MigrateAsync(this.Cancellation);

        Assert.AreEqual(
            "C,D",
            await this.ScalarAsync("SELECT group_concat(Id) FROM (SELECT Id FROM Responses WHERE IsDeleted = 0 ORDER BY Id)"));
    }
}

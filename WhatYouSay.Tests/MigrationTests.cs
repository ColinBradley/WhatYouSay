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
}

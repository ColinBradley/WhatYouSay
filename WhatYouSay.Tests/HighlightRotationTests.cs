using WhatYouSay.Services;

namespace WhatYouSay.Tests;

[TestClass]
public class HighlightRotationTests
{
    [TestMethod]
    public void Every_response_gets_a_turn_before_any_is_repeated()
    {
        var responses = Ids(12);
        var rotation = new HighlightRotation();
        var shown = new List<Guid>();
        Guid? current = null;

        for (var turn = 0; turn < responses.Count; turn++)
        {
            current = rotation.Next(responses: responses, listed: [], current);
            shown.Add(current!.Value);
        }

        CollectionAssert.AreEquivalent(responses, shown);
    }

    [TestMethod]
    public void A_response_that_is_already_listed_on_screen_is_not_highlighted()
    {
        var responses = Ids(6);
        var listed = responses[..3];
        var rotation = new HighlightRotation();
        Guid? current = null;

        for (var turn = 0; turn < 50; turn++)
        {
            current = rotation.Next(responses: responses, listed: listed, current);

            CollectionAssert.DoesNotContain(listed, current!.Value);
        }
    }

    [TestMethod]
    public void Once_all_have_been_seen_the_pick_is_one_not_seen_for_a_while()
    {
        var responses = Ids(9);
        var rotation = new HighlightRotation();
        var shown = new List<Guid>();
        Guid? current = null;

        for (var turn = 0; turn < 200; turn++)
        {
            current = rotation.Next(responses: responses, listed: [], current);

            // Four of the nine are up for the pick, so the five seen most recently never are.
            CollectionAssert.DoesNotContain(shown.TakeLast(5).ToList(), current!.Value);

            shown.Add(current.Value);
        }
    }

    [TestMethod]
    public void A_new_response_comes_before_those_already_seen()
    {
        var responses = Ids(5);
        var rotation = new HighlightRotation();
        Guid? current = null;

        for (var turn = 0; turn < 20; turn++)
        {
            current = rotation.Next(responses: responses, listed: [], current);
        }

        var arrived = Guid.NewGuid();

        Assert.AreEqual(arrived, rotation.Next(responses: [arrived, .. responses], listed: [], current));
    }

    [TestMethod]
    public void The_only_response_stays_highlighted()
    {
        var responses = Ids(1);
        var rotation = new HighlightRotation();

        Assert.AreEqual(responses[0], rotation.Next(responses: responses, listed: [], null));
        Assert.AreEqual(responses[0], rotation.Next(responses: responses, listed: [], responses[0]));
    }

    [TestMethod]
    public void Nothing_is_highlighted_when_the_screen_lists_every_response()
    {
        var responses = Ids(3);
        var rotation = new HighlightRotation();

        Assert.IsNull(rotation.Next(responses: responses, listed: responses, responses[0]));
        Assert.IsNull(rotation.Next(responses: [], listed: [], null));
    }

    [TestMethod]
    public void A_withdrawn_response_is_not_highlighted_again()
    {
        var responses = Ids(4);
        var rotation = new HighlightRotation();
        var withdrawn = rotation.Next(responses: responses, listed: [], null)!.Value;
        var left = responses.Where(id => id != withdrawn).ToList();
        Guid? current = withdrawn;

        for (var turn = 0; turn < 20; turn++)
        {
            current = rotation.Next(responses: left, listed: [], current);

            Assert.AreNotEqual(withdrawn, current);
        }
    }

    private static List<Guid> Ids(int count)
    {
        return [.. Enumerable.Range(0, count).Select(_ => Guid.NewGuid())];
    }
}

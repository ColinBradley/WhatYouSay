namespace WhatYouSay.Services;

/// <summary>
/// Chooses which response to highlight next on one screen.
/// Remembers when each response was last on that screen, so that every response gets a turn.
/// Not safe to share between threads.
/// </summary>
public sealed class HighlightRotation
{
    /// <summary>The turn on which each response was last on screen. Responses never seen have no entry.</summary>
    private readonly Dictionary<Guid, int> mLastSeen = [];

    private int mTurn;

    /// <summary>
    /// Starts a new turn and picks its response at random from those not on screen.
    /// Responses never seen come before the rest.
    /// Once every response has been seen, the pick comes from the half seen longest ago.
    /// </summary>
    /// <param name="responses">Every response that may be shown.</param>
    /// <param name="listed">The responses that the screen already shows somewhere else.</param>
    /// <param name="current">The response highlighted until now, or null when there is none.</param>
    /// <returns>
    /// The response to highlight. Stays on <paramref name="current"/> when it is the only choice.
    /// Null when <paramref name="listed"/> covers every response.
    /// </returns>
    public Guid? Next(IReadOnlyCollection<Guid> responses, IReadOnlyCollection<Guid> listed, Guid? current)
    {
        mTurn++;

        foreach (var gone in mLastSeen.Keys.Except(responses).ToList())
        {
            mLastSeen.Remove(gone);
        }

        foreach (var seen in responses.Where(id => id == current || listed.Contains(id)))
        {
            mLastSeen[seen] = mTurn;
        }

        var waiting = responses.Except(listed).ToList();
        var others = waiting.Where(id => id != current).ToList();

        if (others.Count == 0)
        {
            return waiting.Count == 0 ? null : waiting[0];
        }

        var unseen = others.Where(id => !mLastSeen.ContainsKey(id)).ToList();

        var choices = unseen.Count > 0
            ? unseen
            : [.. others.OrderBy(id => mLastSeen[id]).Take((others.Count + 1) / 2)];

        return choices[Random.Shared.Next(choices.Count)];
    }
}

namespace PlanningPoker.Api.Rooms;

public sealed record RevealedVote(string ParticipantId, string Name, string Card);

public sealed record CardCount(string Card, int Count);

/// <summary>What everyone sees after the cards are turned over.</summary>
/// <param name="Average">Average of the numeric cards, rounded to one decimal; null when nobody played a number.</param>
/// <param name="SuggestedCard">The deck card closest to the average.</param>
/// <param name="Consensus">True when at least one numeric card was played and all numeric cards are equal.</param>
public sealed record RevealResult(
    IReadOnlyList<RevealedVote> Votes,
    IReadOnlyList<CardCount> Distribution,
    double? Average,
    string? SuggestedCard,
    bool Consensus)
{
    public static RevealResult From(IEnumerable<Participant> participants)
    {
        var votes = participants
            .Where(p => p.Vote is not null)
            .OrderBy(p => p.JoinedAt)
            .Select(p => new RevealedVote(p.Id, p.Name, p.Vote!))
            .ToList();

        var distribution = votes
            .GroupBy(v => v.Card)
            .Select(g => new CardCount(g.Key, g.Count()))
            .OrderBy(c => Deck.IndexOf(c.Card))
            .ToList();

        var numbers = votes
            .Select(v => Deck.NumericValue(v.Card))
            .OfType<double>()
            .ToList();

        if (numbers.Count == 0)
        {
            return new RevealResult(votes, distribution, null, null, false);
        }

        var average = Math.Round(numbers.Average(), 1, MidpointRounding.AwayFromZero);
        var consensus = numbers.Distinct().Count() == 1;
        return new RevealResult(votes, distribution, average, Deck.ClosestCard(average), consensus);
    }
}

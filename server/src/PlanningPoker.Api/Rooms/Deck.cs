using System.Globalization;

namespace PlanningPoker.Api.Rooms;

/// <summary>
/// The fixed card deck: a modified Fibonacci sequence plus "?" (no idea) and "coffee" (need a break).
/// Only numeric cards count towards the average.
/// </summary>
public static class Deck
{
    public const string Unsure = "?";
    public const string Coffee = "coffee";

    public static IReadOnlyList<string> Cards { get; } =
        ["0", "1", "2", "3", "5", "8", "13", "21", Unsure, Coffee];

    public static bool Contains(string card) => Cards.Contains(card, StringComparer.Ordinal);

    /// <summary>Position in the deck, used to order the distribution like the cards on the table.</summary>
    public static int IndexOf(string card) => Cards.ToList().IndexOf(card);

    public static double? NumericValue(string card) =>
        double.TryParse(card, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ? value : null;

    /// <summary>
    /// The numeric card closest to <paramref name="average"/>. On a tie the higher card wins,
    /// because underestimating is usually the more expensive mistake.
    /// </summary>
    public static string ClosestCard(double average) =>
        Cards
            .Select(card => (Card: card, Value: NumericValue(card)))
            .Where(c => c.Value is not null)
            .OrderBy(c => Math.Abs(c.Value!.Value - average))
            .ThenByDescending(c => c.Value)
            .First()
            .Card;
}

using PlanningPoker.Api.Rooms;

namespace PlanningPoker.UnitTests;

public class DeckTests
{
    [Theory]
    [InlineData("5", 5d)]
    [InlineData("0", 0d)]
    [InlineData("21", 21d)]
    public void NumericValue_returns_the_number_of_a_numeric_card(string card, double expected) =>
        Deck.NumericValue(card).Should().Be(expected);

    [Theory]
    [InlineData(Deck.Unsure)]
    [InlineData(Deck.Coffee)]
    public void NumericValue_is_null_for_special_cards(string card) =>
        Deck.NumericValue(card).Should().BeNull();

    [Theory]
    [InlineData(4.4, "5")]   // 4.4 is closer to 5 than to 3
    [InlineData(4.0, "5")]   // exact tie between 3 and 5: the higher card wins
    [InlineData(3.9, "3")]
    [InlineData(0.2, "0")]
    [InlineData(17.0, "21")] // tie between 13 and 21
    [InlineData(40.0, "21")] // above the deck: the highest card
    public void ClosestCard_picks_the_nearest_card_and_rounds_ties_up(double average, string expected) =>
        Deck.ClosestCard(average).Should().Be(expected);

    [Fact]
    public void Contains_is_case_sensitive_and_rejects_unknown_cards()
    {
        Deck.Contains("8").Should().BeTrue();
        Deck.Contains("coffee").Should().BeTrue();
        Deck.Contains("COFFEE").Should().BeFalse();
        Deck.Contains("4").Should().BeFalse();
    }
}

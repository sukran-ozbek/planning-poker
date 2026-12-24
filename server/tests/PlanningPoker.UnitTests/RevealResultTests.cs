using PlanningPoker.Api.Rooms;

namespace PlanningPoker.UnitTests;

public class RevealResultTests
{
    [Fact]
    public void Average_counts_only_numeric_cards_and_is_rounded_to_one_decimal()
    {
        var (room, _) = Fixture.RoomWithVotes("3", "5", "5", Deck.Unsure, Deck.Coffee);

        var result = room.Reveal(Fixture.Now);

        result.Average.Should().Be(4.3); // (3 + 5 + 5) / 3 = 4.333...
        result.SuggestedCard.Should().Be("5");
        result.Consensus.Should().BeFalse();
    }

    [Fact]
    public void Distribution_is_grouped_by_card_and_ordered_like_the_deck()
    {
        var (room, _) = Fixture.RoomWithVotes("13", Deck.Coffee, "2", "13", Deck.Unsure, "2", "13");

        var result = room.Reveal(Fixture.Now);

        result.Distribution.Should().Equal(
            new CardCount("2", 2),
            new CardCount("13", 3),
            new CardCount(Deck.Unsure, 1),
            new CardCount(Deck.Coffee, 1));
    }

    [Fact]
    public void Consensus_when_every_numeric_card_is_the_same()
    {
        var (room, _) = Fixture.RoomWithVotes("8", "8", Deck.Unsure);

        var result = room.Reveal(Fixture.Now);

        result.Consensus.Should().BeTrue();
        result.Average.Should().Be(8);
        result.SuggestedCard.Should().Be("8");
    }

    [Fact]
    public void Only_special_cards_means_no_average_and_no_consensus()
    {
        var (room, _) = Fixture.RoomWithVotes(Deck.Unsure, Deck.Coffee);

        var result = room.Reveal(Fixture.Now);

        result.Average.Should().BeNull();
        result.SuggestedCard.Should().BeNull();
        result.Consensus.Should().BeFalse();
        result.Votes.Should().HaveCount(2);
    }

    [Fact]
    public void Revealing_with_no_votes_gives_an_empty_result()
    {
        var (room, _) = Fixture.RoomWithVotes(null, null);

        var result = room.Reveal(Fixture.Now);

        result.Votes.Should().BeEmpty();
        result.Distribution.Should().BeEmpty();
        result.Average.Should().BeNull();
    }

    [Fact]
    public void Votes_list_people_who_voted_in_joining_order_and_skips_the_rest()
    {
        var (room, people) = Fixture.RoomWithVotes("5", null, "3");

        var result = room.Reveal(Fixture.Now);

        result.Votes.Should().Equal(
            new RevealedVote(people[0].Id, "Person 1", "5"),
            new RevealedVote(people[2].Id, "Person 3", "3"));
    }
}

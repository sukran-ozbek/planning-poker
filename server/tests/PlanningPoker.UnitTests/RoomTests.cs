using PlanningPoker.Api.Rooms;

namespace PlanningPoker.UnitTests;

public class RoomTests
{
    [Fact]
    public void AddParticipant_trims_the_name_and_gives_a_unique_id()
    {
        var room = Fixture.NewRoom();

        var ayse = room.AddParticipant("  Ayşe  ", Fixture.Now);
        var mehmet = room.AddParticipant("Mehmet", Fixture.Now);

        ayse.Name.Should().Be("Ayşe");
        ayse.Id.Should().NotBe(mehmet.Id);
        room.ParticipantCount.Should().Be(2);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a name that is far too long for the table")]
    [InlineData("bad\nname")]
    public void AddParticipant_rejects_invalid_names(string name)
    {
        var room = Fixture.NewRoom();

        var act = () => room.AddParticipant(name, Fixture.Now);

        act.Should().Throw<RoomException>();
        room.ParticipantCount.Should().Be(0);
    }

    [Fact]
    public void AddParticipant_rejects_people_once_the_room_is_full()
    {
        var room = Fixture.NewRoom(maxParticipants: 2);
        room.AddParticipant("One", Fixture.Now);
        room.AddParticipant("Two", Fixture.Now);

        var act = () => room.AddParticipant("Three", Fixture.Now);

        act.Should().Throw<RoomException>().WithMessage("*full*");
    }

    [Fact]
    public void State_shows_who_voted_but_never_the_card_before_reveal()
    {
        var (room, people) = Fixture.RoomWithVotes("13", null);

        var state = room.GetState();

        state.IsRevealed.Should().BeFalse();
        state.Result.Should().BeNull();
        state.Participants.Should().Equal(
            new ParticipantInfo(people[0].Id, "Person 1", HasVoted: true),
            new ParticipantInfo(people[1].Id, "Person 2", HasVoted: false));
        state.Deck.Should().Equal(Deck.Cards);
    }

    [Fact]
    public void State_includes_the_result_after_reveal_so_late_joiners_see_it()
    {
        var (room, _) = Fixture.RoomWithVotes("2", "3");
        room.Reveal(Fixture.Now);

        var state = room.GetState();

        state.IsRevealed.Should().BeTrue();
        state.Result!.Average.Should().Be(2.5);
    }

    [Fact]
    public void Voting_again_replaces_the_card_and_null_takes_it_back()
    {
        var (room, people) = Fixture.RoomWithVotes("3");
        var id = people[0].Id;

        room.CastVote(id, "8", Fixture.Now).Should().BeTrue();
        room.Reveal(Fixture.Now).Votes.Single().Card.Should().Be("8");

        room.StartNewRound(Fixture.Now);
        room.CastVote(id, "5", Fixture.Now);
        room.CastVote(id, null, Fixture.Now).Should().BeFalse();
        room.GetState().Participants.Single().HasVoted.Should().BeFalse();
    }

    [Fact]
    public void CastVote_rejects_a_card_that_is_not_in_the_deck()
    {
        var (room, people) = Fixture.RoomWithVotes((string?)null);

        var act = () => room.CastVote(people[0].Id, "4", Fixture.Now);

        act.Should().Throw<RoomException>().WithMessage("*not a card*");
    }

    [Fact]
    public void CastVote_is_not_allowed_after_reveal()
    {
        var (room, people) = Fixture.RoomWithVotes("3");
        room.Reveal(Fixture.Now);

        var act = () => room.CastVote(people[0].Id, "5", Fixture.Now);

        act.Should().Throw<RoomException>().WithMessage("*already revealed*");
    }

    [Fact]
    public void CastVote_from_someone_who_left_is_rejected()
    {
        var (room, people) = Fixture.RoomWithVotes((string?)null);
        room.RemoveParticipant(people[0].Id, Fixture.Now);

        var act = () => room.CastVote(people[0].Id, "5", Fixture.Now);

        act.Should().Throw<RoomException>();
    }

    [Fact]
    public void Reveal_twice_returns_the_same_result()
    {
        var (room, _) = Fixture.RoomWithVotes("3", "5");

        var first = room.Reveal(Fixture.Now);
        var second = room.Reveal(Fixture.Now);

        second.Should().BeEquivalentTo(first);
    }

    [Fact]
    public void StartNewRound_clears_votes_hides_cards_and_increments_the_round()
    {
        var (room, _) = Fixture.RoomWithVotes("3", "5");
        room.Reveal(Fixture.Now);

        var round = room.StartNewRound(Fixture.Now);

        round.Should().Be(2);
        var state = room.GetState();
        state.IsRevealed.Should().BeFalse();
        state.Result.Should().BeNull();
        state.Participants.Should().OnlyContain(p => !p.HasVoted);
    }

    [Fact]
    public void A_participant_who_leaves_disappears_from_the_result()
    {
        var (room, people) = Fixture.RoomWithVotes("3", "21");

        room.RemoveParticipant(people[1].Id, Fixture.Now).Should().BeTrue();

        room.Reveal(Fixture.Now).Average.Should().Be(3);
    }

    [Fact]
    public void Every_change_updates_last_activity()
    {
        var room = Fixture.NewRoom();
        var later = Fixture.Now.AddMinutes(5);

        var person = room.AddParticipant("Ayşe", later);
        room.LastActivityAt.Should().Be(later);

        room.CastVote(person.Id, "1", later.AddMinutes(1));
        room.LastActivityAt.Should().Be(later.AddMinutes(1));
    }

    [Fact]
    public async Task Concurrent_votes_are_all_counted()
    {
        var room = Fixture.NewRoom(maxParticipants: 30);
        var people = Enumerable.Range(1, 30).Select(i => room.AddParticipant($"P{i}", Fixture.Now)).ToList();

        await Task.WhenAll(people.Select(p => Task.Run(() => room.CastVote(p.Id, "5", Fixture.Now))));

        room.Reveal(Fixture.Now).Distribution.Should().Equal(new CardCount("5", 30));
    }
}

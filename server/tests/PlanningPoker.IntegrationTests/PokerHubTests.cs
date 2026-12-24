using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using PlanningPoker.Api.Hubs;
using PlanningPoker.Api.Rooms;

namespace PlanningPoker.IntegrationTests;

public class PokerHubTests(PokerApiFactory factory) : IClassFixture<PokerApiFactory>
{
    [Fact]
    public async Task Joining_returns_the_room_and_tells_the_others()
    {
        var roomId = await PokerClient.CreateRoomAsync(factory);
        await using var ayse = await PokerClient.ConnectAsync(factory);
        await using var mehmet = await PokerClient.ConnectAsync(factory);

        await ayse.JoinAsync(roomId, "Ayşe");
        var joined = await mehmet.JoinAsync(roomId, "Mehmet");

        joined.Room.Id.Should().Be(roomId);
        joined.Room.Deck.Should().Equal(Deck.Cards);
        joined.Room.Participants.Select(p => p.Name).Should().Equal("Ayşe", "Mehmet");

        var args = await ayse.WaitForAsync(nameof(IPokerClient.ParticipantJoined));
        ((ParticipantInfo)args[0]!).Should().Be(new ParticipantInfo(mehmet.ParticipantId, "Mehmet", false));
    }

    [Fact]
    public async Task A_vote_is_broadcast_without_its_value()
    {
        var roomId = await PokerClient.CreateRoomAsync(factory);
        await using var ayse = await PokerClient.ConnectAsync(factory);
        await using var mehmet = await PokerClient.ConnectAsync(factory);
        await ayse.JoinAsync(roomId, "Ayşe");
        await mehmet.JoinAsync(roomId, "Mehmet");

        await mehmet.VoteAsync("8");

        var args = await ayse.WaitForAsync(nameof(IPokerClient.VoteStatusChanged));
        args.Should().Equal(mehmet.ParticipantId, true);

        // A late joiner sees that Mehmet voted, but not what he played.
        await using var zeynep = await PokerClient.ConnectAsync(factory);
        var state = (await zeynep.JoinAsync(roomId, "Zeynep")).Room;
        state.Participants.Single(p => p.Id == mehmet.ParticipantId).HasVoted.Should().BeTrue();
        state.Result.Should().BeNull();
    }

    [Fact]
    public async Task Reveal_sends_the_result_to_everyone_and_a_new_round_clears_it()
    {
        var roomId = await PokerClient.CreateRoomAsync(factory);
        await using var ayse = await PokerClient.ConnectAsync(factory);
        await using var mehmet = await PokerClient.ConnectAsync(factory);
        await ayse.JoinAsync(roomId, "Ayşe");
        await mehmet.JoinAsync(roomId, "Mehmet");
        await ayse.VoteAsync("3");
        await mehmet.VoteAsync("5");

        await ayse.RevealAsync();

        foreach (var client in new[] { ayse, mehmet })
        {
            var result = (RevealResult)(await client.WaitForAsync(nameof(IPokerClient.VotesRevealed)))[0]!;
            result.Average.Should().Be(4);
            result.SuggestedCard.Should().Be("5");
            result.Votes.Select(v => (v.Name, v.Card)).Should().Equal(("Ayşe", "3"), ("Mehmet", "5"));
        }

        await mehmet.StartNewRoundAsync();

        var round = await ayse.WaitForAsync(nameof(IPokerClient.RoundStarted));
        round.Should().Equal(2);
        await using var late = await PokerClient.ConnectAsync(factory);
        var state = (await late.JoinAsync(roomId, "Late")).Room;
        state.IsRevealed.Should().BeFalse();
        state.Participants.Should().OnlyContain(p => !p.HasVoted);
    }

    [Fact]
    public async Task Closing_the_connection_removes_the_participant()
    {
        var roomId = await PokerClient.CreateRoomAsync(factory);
        await using var ayse = await PokerClient.ConnectAsync(factory);
        var mehmet = await PokerClient.ConnectAsync(factory);
        await ayse.JoinAsync(roomId, "Ayşe");
        await mehmet.JoinAsync(roomId, "Mehmet");
        var mehmetId = mehmet.ParticipantId;

        await mehmet.DisposeAsync();

        var args = await ayse.WaitForAsync(nameof(IPokerClient.ParticipantLeft));
        args.Should().Equal(mehmetId);
    }

    [Fact]
    public async Task Rule_violations_reach_the_client_as_readable_errors()
    {
        var roomId = await PokerClient.CreateRoomAsync(factory);
        await using var ayse = await PokerClient.ConnectAsync(factory);

        var notJoined = () => ayse.VoteAsync("5");
        await notJoined.Should().ThrowAsync<HubException>().WithMessage("*Join a room first.*");

        var unknownRoom = () => ayse.JoinAsync("zzzz9999", "Ayşe");
        await unknownRoom.Should().ThrowAsync<HubException>().WithMessage("*'zzzz9999' was not found*");

        var emptyName = () => ayse.JoinAsync(roomId, "  ");
        await emptyName.Should().ThrowAsync<HubException>().WithMessage("*enter your name*");

        await ayse.JoinAsync(roomId, "Ayşe");
        var badCard = () => ayse.VoteAsync("4");
        await badCard.Should().ThrowAsync<HubException>().WithMessage("*'4' is not a card*");

        // After errors the connection is still usable.
        ayse.Connection.State.Should().Be(HubConnectionState.Connected);
        await ayse.VoteAsync("5");
    }

    [Fact]
    public async Task Events_stay_inside_their_room()
    {
        var roomA = await PokerClient.CreateRoomAsync(factory);
        var roomB = await PokerClient.CreateRoomAsync(factory);
        await using var inA = await PokerClient.ConnectAsync(factory);
        await using var inB = await PokerClient.ConnectAsync(factory);
        await using var alsoInB = await PokerClient.ConnectAsync(factory);
        await inA.JoinAsync(roomA, "A");
        await inB.JoinAsync(roomB, "B");
        await alsoInB.JoinAsync(roomB, "B2");

        await alsoInB.VoteAsync("1");
        await inB.WaitForAsync(nameof(IPokerClient.VoteStatusChanged));

        inA.EventNames.Should().BeEmpty();
    }
}

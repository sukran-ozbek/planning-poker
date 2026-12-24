using Microsoft.AspNetCore.SignalR;
using PlanningPoker.Api.Rooms;

namespace PlanningPoker.Api.Hubs;

/// <summary>
/// Real-time API of a room. Each SignalR group is one room. A connection joins exactly one room,
/// and leaving is simply closing the connection (tab closed, network lost, page changed).
/// </summary>
public sealed class PokerHub(RoomService rooms, TimeProvider time) : Hub<IPokerClient>
{
    public const string Path = "/hubs/poker";

    public async Task<JoinRoomResponse> JoinRoom(string roomId, string name)
    {
        var (room, participant) = rooms.Join(Context.ConnectionId, roomId, name);

        await Groups.AddToGroupAsync(Context.ConnectionId, room.Id);
        await Clients.OthersInGroup(room.Id).ParticipantJoined(ParticipantInfo.From(participant));

        return new JoinRoomResponse(participant.Id, room.GetState());
    }

    /// <param name="card">A card from the deck, or null to take your card back.</param>
    public async Task CastVote(string? card)
    {
        var (room, participantId) = CurrentRoom();
        var hasVoted = room.CastVote(participantId, card, time.GetUtcNow());

        await Clients.Group(room.Id).VoteStatusChanged(participantId, hasVoted);
    }

    public async Task Reveal()
    {
        var (room, _) = CurrentRoom();
        var result = room.Reveal(time.GetUtcNow());

        await Clients.Group(room.Id).VotesRevealed(result);
    }

    public async Task StartNewRound()
    {
        var (room, _) = CurrentRoom();
        var round = room.StartNewRound(time.GetUtcNow());

        await Clients.Group(room.Id).RoundStarted(round);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        // SignalR removes the connection from its groups by itself; we only update the room.
        var membership = rooms.Leave(Context.ConnectionId);
        if (membership is not null)
        {
            await Clients.Group(membership.RoomId).ParticipantLeft(membership.ParticipantId);
        }

        await base.OnDisconnectedAsync(exception);
    }

    private (Room Room, string ParticipantId) CurrentRoom()
    {
        var membership = rooms.GetMembership(Context.ConnectionId);
        return (rooms.GetRoom(membership.RoomId), membership.ParticipantId);
    }
}

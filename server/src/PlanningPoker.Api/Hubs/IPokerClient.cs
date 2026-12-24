using PlanningPoker.Api.Rooms;

namespace PlanningPoker.Api.Hubs;

/// <summary>
/// Events the server pushes to the browsers in a room. A strongly typed hub client means
/// a typo in an event name is a compile error instead of a silent no-op.
/// </summary>
public interface IPokerClient
{
    Task ParticipantJoined(ParticipantInfo participant);

    Task ParticipantLeft(string participantId);

    /// <summary>Someone played or took back a card. Only <c>hasVoted</c> is sent, never the card.</summary>
    Task VoteStatusChanged(string participantId, bool hasVoted);

    Task VotesRevealed(RevealResult result);

    Task RoundStarted(int round);
}

public sealed record JoinRoomResponse(string ParticipantId, RoomState Room);

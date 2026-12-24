using System.Collections.Concurrent;
using Microsoft.Extensions.Options;

namespace PlanningPoker.Api.Rooms;

/// <summary>Where a SignalR connection sits: which room, and as which participant.</summary>
public sealed record Membership(string RoomId, string ParticipantId);

/// <summary>
/// In-memory store of rooms and of which connection belongs to which participant.
/// Registered as a singleton; the state is lost on restart, which is fine for a planning session.
/// </summary>
public sealed class RoomService(
    IRoomCodeGenerator codeGenerator,
    TimeProvider time,
    IOptions<RoomOptions> options,
    ILogger<RoomService> logger)
{
    private readonly ConcurrentDictionary<string, Room> _rooms = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, Membership> _connections = new(StringComparer.Ordinal);
    private readonly RoomOptions _options = options.Value;

    public int RoomCount => _rooms.Count;

    public Room CreateRoom()
    {
        if (_rooms.Count >= _options.MaxRooms)
        {
            throw new RoomException("The server has reached its room limit. Please try again later.");
        }

        // A collision is astronomically unlikely, but TryAdd makes it impossible to overwrite a room.
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var room = new Room(codeGenerator.NewCode(), time.GetUtcNow(), _options.MaxParticipantsPerRoom);
            if (_rooms.TryAdd(room.Id, room))
            {
                logger.LogInformation("Room {RoomId} created ({RoomCount} rooms open)", room.Id, _rooms.Count);
                return room;
            }
        }

        throw new InvalidOperationException("Could not generate a unique room code.");
    }

    public bool TryGetRoom(string roomId, out Room room) =>
        _rooms.TryGetValue(Normalize(roomId), out room!);

    public Room GetRoom(string roomId) =>
        TryGetRoom(roomId, out var room) ? room : throw new RoomNotFoundException(roomId);

    public (Room Room, Participant Participant) Join(string connectionId, string roomId, string name)
    {
        if (_connections.ContainsKey(connectionId))
        {
            throw new RoomException("This connection has already joined a room.");
        }

        var room = GetRoom(roomId);
        var participant = room.AddParticipant(name, time.GetUtcNow());

        if (!_connections.TryAdd(connectionId, new Membership(room.Id, participant.Id)))
        {
            // Two JoinRoom calls raced on the same connection: undo the second one.
            room.RemoveParticipant(participant.Id, time.GetUtcNow());
            throw new RoomException("This connection has already joined a room.");
        }

        logger.LogInformation("Participant {ParticipantId} joined room {RoomId}", participant.Id, room.Id);
        return (room, participant);
    }

    public Membership GetMembership(string connectionId) =>
        _connections.TryGetValue(connectionId, out var membership)
            ? membership
            : throw new RoomException("Join a room first.");

    /// <summary>Removes the participant behind a connection. Returns null if the connection never joined.</summary>
    public Membership? Leave(string connectionId)
    {
        if (!_connections.TryRemove(connectionId, out var membership))
        {
            return null;
        }

        if (_rooms.TryGetValue(membership.RoomId, out var room))
        {
            room.RemoveParticipant(membership.ParticipantId, time.GetUtcNow());
        }

        logger.LogInformation("Participant {ParticipantId} left room {RoomId}", membership.ParticipantId, membership.RoomId);
        return membership;
    }

    /// <summary>Deletes rooms that have been empty for longer than <see cref="RoomOptions.EmptyRoomLifetime"/>.</summary>
    public int RemoveIdleRooms()
    {
        var cutoff = time.GetUtcNow() - _options.EmptyRoomLifetime;
        var removed = 0;

        foreach (var (id, room) in _rooms)
        {
            if (room.ParticipantCount == 0 && room.LastActivityAt <= cutoff && _rooms.TryRemove(id, out _))
            {
                removed++;
            }
        }

        if (removed > 0)
        {
            logger.LogInformation("Removed {Removed} idle rooms ({RoomCount} still open)", removed, _rooms.Count);
        }

        return removed;
    }

    private static string Normalize(string roomId) => (roomId ?? string.Empty).Trim().ToLowerInvariant();
}

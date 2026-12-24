namespace PlanningPoker.Api.Rooms;

/// <summary>
/// A request that breaks a room rule (unknown room, invalid card, room full...).
/// The message is safe to show to the user; the hub filter turns it into a <c>HubException</c>.
/// </summary>
public class RoomException(string message) : Exception(message);

public sealed class RoomNotFoundException(string roomId) : RoomException($"Room '{roomId}' was not found.");

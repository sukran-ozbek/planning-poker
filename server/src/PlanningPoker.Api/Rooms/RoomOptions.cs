namespace PlanningPoker.Api.Rooms;

public sealed class RoomOptions
{
    public const string SectionName = "Rooms";

    /// <summary>Rooms live in memory, so the total is capped to keep the server's memory bounded.</summary>
    public int MaxRooms { get; set; } = 1000;

    public int MaxParticipantsPerRoom { get; set; } = 30;

    /// <summary>How long a room with nobody in it is kept, so a page refresh or a link shared later still works.</summary>
    public TimeSpan EmptyRoomLifetime { get; set; } = TimeSpan.FromMinutes(30);

    public TimeSpan CleanupInterval { get; set; } = TimeSpan.FromMinutes(1);
}

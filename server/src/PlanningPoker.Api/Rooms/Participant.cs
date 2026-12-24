namespace PlanningPoker.Api.Rooms;

public sealed class Participant(string id, string name, DateTimeOffset joinedAt)
{
    public string Id { get; } = id;
    public string Name { get; } = name;
    public DateTimeOffset JoinedAt { get; } = joinedAt;

    /// <summary>The card this participant picked in the current round, or null if they have not voted.</summary>
    public string? Vote { get; internal set; }
}

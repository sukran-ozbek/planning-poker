using PlanningPoker.Api.Rooms;

namespace PlanningPoker.UnitTests;

internal static class Fixture
{
    public static readonly DateTimeOffset Now = new(2026, 12, 24, 9, 0, 0, TimeSpan.Zero);

    public static Room NewRoom(int maxParticipants = 10) => new("abcd2345", Now, maxParticipants);

    /// <summary>Adds one participant per card (null = did not vote), joining one second apart.</summary>
    public static (Room Room, List<Participant> People) RoomWithVotes(params string?[] cards)
    {
        var room = NewRoom(maxParticipants: Math.Max(cards.Length, 1));
        var people = new List<Participant>();
        for (var i = 0; i < cards.Length; i++)
        {
            var person = room.AddParticipant($"Person {i + 1}", Now.AddSeconds(i));
            if (cards[i] is { } card)
            {
                room.CastVote(person.Id, card, Now.AddSeconds(i));
            }

            people.Add(person);
        }

        return (room, people);
    }
}

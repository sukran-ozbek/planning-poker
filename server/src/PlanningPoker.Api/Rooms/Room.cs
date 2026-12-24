namespace PlanningPoker.Api.Rooms;

/// <summary>
/// One planning poker table. All state changes go through a private lock, so the hub can call
/// these methods from many connections at once. Vote values never leave the room before
/// <see cref="Reveal"/>: snapshots only say whether someone has voted.
/// </summary>
public sealed class Room
{
    public const int MaxNameLength = 30;

    private readonly object _gate = new();
    private readonly Dictionary<string, Participant> _participants = new(StringComparer.Ordinal);
    private readonly int _maxParticipants;

    public Room(string id, DateTimeOffset createdAt, int maxParticipants)
    {
        Id = id;
        CreatedAt = createdAt;
        LastActivityAt = createdAt;
        _maxParticipants = maxParticipants;
    }

    public string Id { get; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset LastActivityAt { get; private set; }
    public bool IsRevealed { get; private set; }
    public int Round { get; private set; } = 1;

    public int ParticipantCount
    {
        get { lock (_gate) { return _participants.Count; } }
    }

    public Participant AddParticipant(string name, DateTimeOffset now)
    {
        var cleanName = NormalizeName(name);

        lock (_gate)
        {
            if (_participants.Count >= _maxParticipants)
            {
                throw new RoomException($"This room is full ({_maxParticipants} people).");
            }

            var participant = new Participant(Guid.NewGuid().ToString("N"), cleanName, now);
            _participants.Add(participant.Id, participant);
            LastActivityAt = now;
            return participant;
        }
    }

    public bool RemoveParticipant(string participantId, DateTimeOffset now)
    {
        lock (_gate)
        {
            var removed = _participants.Remove(participantId);
            if (removed)
            {
                LastActivityAt = now;
            }

            return removed;
        }
    }

    /// <summary>Plays a card, or takes it back when <paramref name="card"/> is null.</summary>
    /// <returns>True if the participant has a card on the table after the call.</returns>
    public bool CastVote(string participantId, string? card, DateTimeOffset now)
    {
        if (card is not null && !Deck.Contains(card))
        {
            throw new RoomException($"'{card}' is not a card in this deck.");
        }

        lock (_gate)
        {
            var participant = GetParticipant(participantId);
            if (IsRevealed)
            {
                throw new RoomException("The cards are already revealed. Start a new round to vote again.");
            }

            participant.Vote = card;
            LastActivityAt = now;
            return card is not null;
        }
    }

    /// <summary>Turns the cards over. Calling it twice returns the same result.</summary>
    public RevealResult Reveal(DateTimeOffset now)
    {
        lock (_gate)
        {
            IsRevealed = true;
            LastActivityAt = now;
            return RevealResult.From(_participants.Values);
        }
    }

    /// <summary>Clears every vote and hides the cards again.</summary>
    /// <returns>The new round number.</returns>
    public int StartNewRound(DateTimeOffset now)
    {
        lock (_gate)
        {
            foreach (var participant in _participants.Values)
            {
                participant.Vote = null;
            }

            IsRevealed = false;
            Round++;
            LastActivityAt = now;
            return Round;
        }
    }

    public RoomState GetState()
    {
        lock (_gate)
        {
            var participants = _participants.Values
                .OrderBy(p => p.JoinedAt)
                .Select(ParticipantInfo.From)
                .ToList();

            return new RoomState(
                Id,
                Round,
                IsRevealed,
                Deck.Cards,
                participants,
                IsRevealed ? RevealResult.From(_participants.Values) : null);
        }
    }

    public ParticipantInfo GetParticipantInfo(string participantId)
    {
        lock (_gate)
        {
            return ParticipantInfo.From(GetParticipant(participantId));
        }
    }

    internal static string NormalizeName(string? name)
    {
        var trimmed = (name ?? string.Empty).Trim();
        if (trimmed.Length == 0)
        {
            throw new RoomException("Please enter your name.");
        }

        if (trimmed.Length > MaxNameLength)
        {
            throw new RoomException($"Names can be at most {MaxNameLength} characters.");
        }

        if (trimmed.Any(char.IsControl))
        {
            throw new RoomException("Names cannot contain control characters.");
        }

        return trimmed;
    }

    private Participant GetParticipant(string participantId) =>
        _participants.TryGetValue(participantId, out var participant)
            ? participant
            : throw new RoomException("You are not in this room any more. Please join again.");
}

/// <summary>What everyone may know about a participant: never the card itself.</summary>
public sealed record ParticipantInfo(string Id, string Name, bool HasVoted)
{
    public static ParticipantInfo From(Participant p) => new(p.Id, p.Name, p.Vote is not null);
}

/// <summary>The room as a newly joined client sees it. <see cref="Result"/> is only set once the cards are revealed.</summary>
public sealed record RoomState(
    string Id,
    int Round,
    bool IsRevealed,
    IReadOnlyList<string> Deck,
    IReadOnlyList<ParticipantInfo> Participants,
    RevealResult? Result);

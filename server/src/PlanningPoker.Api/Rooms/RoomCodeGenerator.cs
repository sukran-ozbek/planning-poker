using System.Security.Cryptography;

namespace PlanningPoker.Api.Rooms;

public interface IRoomCodeGenerator
{
    string NewCode();
}

/// <summary>
/// 8 random characters from an alphabet without look-alikes (no 0/o, 1/l/i), so a code can be read out
/// in a meeting. 31^8 ≈ 850 billion codes: rooms cannot be found by guessing.
/// </summary>
public sealed class RoomCodeGenerator : IRoomCodeGenerator
{
    public const int Length = 8;
    public const string Alphabet = "23456789abcdefghjkmnpqrstuvwxyz";

    public string NewCode() => RandomNumberGenerator.GetString(Alphabet, Length);

    public static bool IsWellFormed(string? code) =>
        code is { Length: Length } && code.All(c => Alphabet.Contains(c));
}

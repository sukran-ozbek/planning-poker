using PlanningPoker.Api.Rooms;

namespace PlanningPoker.UnitTests;

public class RoomCodeGeneratorTests
{
    [Fact]
    public void Codes_use_the_readable_alphabet_and_do_not_repeat()
    {
        var generator = new RoomCodeGenerator();

        var codes = Enumerable.Range(0, 1000).Select(_ => generator.NewCode()).ToList();

        codes.Should().OnlyContain(c => RoomCodeGenerator.IsWellFormed(c));
        codes.Should().OnlyHaveUniqueItems();
        string.Concat(codes).Should().NotContainAny("0", "1", "o", "l", "i");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("ABCD2345")]
    [InlineData("abcd2340")]
    public void IsWellFormed_rejects_other_strings(string? code) =>
        RoomCodeGenerator.IsWellFormed(code).Should().BeFalse();
}

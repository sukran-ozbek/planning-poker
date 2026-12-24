using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using PlanningPoker.Api.Rooms;

namespace PlanningPoker.UnitTests;

public class RoomServiceTests
{
    private readonly FakeTimeProvider _time = new(Fixture.Now);

    private RoomService CreateService(RoomOptions? options = null, IRoomCodeGenerator? codes = null) =>
        new(codes ?? new RoomCodeGenerator(), _time, Options.Create(options ?? new RoomOptions()),
            NullLogger<RoomService>.Instance);

    [Fact]
    public void CreateRoom_returns_a_well_formed_code_that_can_be_found_case_insensitively()
    {
        var service = CreateService();

        var room = service.CreateRoom();

        RoomCodeGenerator.IsWellFormed(room.Id).Should().BeTrue();
        service.TryGetRoom($" {room.Id.ToUpperInvariant()} ", out var found).Should().BeTrue();
        found.Should().BeSameAs(room);
    }

    [Fact]
    public void CreateRoom_retries_when_a_code_is_already_taken()
    {
        var service = CreateService(codes: new SequenceCodes("aaaa2222", "aaaa2222", "bbbb3333"));

        var first = service.CreateRoom();
        var second = service.CreateRoom();

        first.Id.Should().Be("aaaa2222");
        second.Id.Should().Be("bbbb3333");
    }

    [Fact]
    public void CreateRoom_fails_once_the_room_limit_is_reached()
    {
        var service = CreateService(new RoomOptions { MaxRooms = 2 });
        service.CreateRoom();
        service.CreateRoom();

        var act = () => service.CreateRoom();

        act.Should().Throw<RoomException>().WithMessage("*room limit*");
    }

    [Fact]
    public void Join_records_the_connection_and_Leave_removes_the_participant()
    {
        var service = CreateService();
        var room = service.CreateRoom();

        var (_, participant) = service.Join("conn-1", room.Id, "Ayşe");

        service.GetMembership("conn-1").Should().Be(new Membership(room.Id, participant.Id));
        room.ParticipantCount.Should().Be(1);

        service.Leave("conn-1").Should().Be(new Membership(room.Id, participant.Id));
        room.ParticipantCount.Should().Be(0);
        service.Leave("conn-1").Should().BeNull();
    }

    [Fact]
    public void Join_an_unknown_room_throws_room_not_found()
    {
        var service = CreateService();

        var act = () => service.Join("conn-1", "zzzz9999", "Ayşe");

        act.Should().Throw<RoomNotFoundException>();
    }

    [Fact]
    public void A_connection_can_join_only_one_room()
    {
        var service = CreateService();
        var room = service.CreateRoom();
        service.Join("conn-1", room.Id, "Ayşe");

        var act = () => service.Join("conn-1", room.Id, "Ayşe again");

        act.Should().Throw<RoomException>().WithMessage("*already joined*");
        room.ParticipantCount.Should().Be(1);
    }

    [Fact]
    public void GetMembership_without_joining_throws()
    {
        var service = CreateService();

        var act = () => service.GetMembership("nobody");

        act.Should().Throw<RoomException>().WithMessage("Join a room first.");
    }

    [Fact]
    public void RemoveIdleRooms_keeps_rooms_with_people_and_recently_emptied_rooms()
    {
        var service = CreateService(new RoomOptions { EmptyRoomLifetime = TimeSpan.FromMinutes(30) });
        var busy = service.CreateRoom();
        var abandoned = service.CreateRoom();
        var recentlyEmptied = service.CreateRoom();
        service.Join("busy", busy.Id, "Ayşe");

        _time.Advance(TimeSpan.FromMinutes(20));
        service.Join("recent", recentlyEmptied.Id, "Mehmet");
        service.Leave("recent");

        _time.Advance(TimeSpan.FromMinutes(15)); // abandoned: 35 min idle, recentlyEmptied: 15 min

        service.RemoveIdleRooms().Should().Be(1);
        service.TryGetRoom(abandoned.Id, out _).Should().BeFalse();
        service.TryGetRoom(busy.Id, out _).Should().BeTrue();
        service.TryGetRoom(recentlyEmptied.Id, out _).Should().BeTrue();
    }

    private sealed class SequenceCodes(params string[] codes) : IRoomCodeGenerator
    {
        private int _next;
        public string NewCode() => codes[_next++];
    }
}

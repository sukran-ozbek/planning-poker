using System.Net;
using System.Net.Http.Json;
using PlanningPoker.Api.Rooms;

namespace PlanningPoker.IntegrationTests;

public class RoomEndpointsTests(PokerApiFactory factory) : IClassFixture<PokerApiFactory>
{
    private readonly HttpClient _http = factory.CreateClient();

    [Fact]
    public async Task Post_rooms_creates_a_room_that_can_be_read_back()
    {
        var response = await _http.PostAsync("/api/rooms", content: null);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await response.Content.ReadFromJsonAsync<CreateRoomResponse>();
        RoomCodeGenerator.IsWellFormed(created!.Id).Should().BeTrue();
        response.Headers.Location!.ToString().Should().Be($"/api/rooms/{created.Id}");

        var summary = await _http.GetFromJsonAsync<RoomSummary>($"/api/rooms/{created.Id}");
        summary.Should().Be(new RoomSummary(created.Id, 0, 1, false));
    }

    [Fact]
    public async Task Get_unknown_room_is_a_404_problem()
    {
        var response = await _http.GetAsync("/api/rooms/zzzz9999");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task Get_deck_lists_the_cards()
    {
        var deck = await _http.GetFromJsonAsync<string[]>("/api/deck");

        deck.Should().Equal(Deck.Cards);
    }

    [Fact]
    public async Task Health_endpoint_is_healthy()
    {
        var response = await _http.GetStringAsync("/health");

        response.Should().Be("Healthy");
    }
}

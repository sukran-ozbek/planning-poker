namespace PlanningPoker.Api.Rooms;

public sealed record CreateRoomResponse(string Id);

public sealed record RoomSummary(string Id, int ParticipantCount, int Round, bool IsRevealed);

public static class RoomEndpoints
{
    public static IEndpointRouteBuilder MapRoomEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api");

        group.MapPost("/rooms", (RoomService rooms) =>
        {
            try
            {
                var room = rooms.CreateRoom();
                return Results.Created($"/api/rooms/{room.Id}", new CreateRoomResponse(room.Id));
            }
            catch (RoomException ex)
            {
                return Results.Problem(ex.Message, statusCode: StatusCodes.Status503ServiceUnavailable);
            }
        });

        // Lets the client tell "wrong link" apart from "connection problem" before it opens the hub.
        group.MapGet("/rooms/{id}", (string id, RoomService rooms) =>
            rooms.TryGetRoom(id, out var room)
                ? Results.Ok(new RoomSummary(room.Id, room.ParticipantCount, room.Round, room.IsRevealed))
                : Results.Problem($"Room '{id}' was not found.", statusCode: StatusCodes.Status404NotFound));

        group.MapGet("/deck", () => Deck.Cards);

        return app;
    }
}

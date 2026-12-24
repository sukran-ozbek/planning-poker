using Microsoft.Extensions.Options;

namespace PlanningPoker.Api.Rooms;

/// <summary>Periodically deletes rooms nobody has been in for a while, so memory does not grow forever.</summary>
public sealed class RoomCleanupService(
    RoomService rooms,
    TimeProvider time,
    IOptions<RoomOptions> options,
    ILogger<RoomCleanupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.Value.CleanupInterval, time);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                rooms.RemoveIdleRooms();
            }
            catch (Exception ex)
            {
                // One failed sweep must not stop the next ones.
                logger.LogError(ex, "Room cleanup failed");
            }
        }
    }
}

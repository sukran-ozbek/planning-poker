using Microsoft.AspNetCore.SignalR;
using PlanningPoker.Api.Rooms;

namespace PlanningPoker.Api.Hubs;

/// <summary>
/// SignalR hides exception messages from clients by default (good: no stack traces leak).
/// Room rule violations are meant for the user, so this filter re-throws them as
/// <see cref="HubException"/>, whose message does reach the client.
/// </summary>
public sealed class RoomExceptionHubFilter : IHubFilter
{
    public async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext invocationContext,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        try
        {
            return await next(invocationContext);
        }
        catch (RoomException ex)
        {
            throw new HubException(ex.Message);
        }
    }
}

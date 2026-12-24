using Microsoft.AspNetCore.SignalR;
using PlanningPoker.Api.Rooms;

namespace PlanningPoker.Api.Hubs;

/// <summary>
/// SignalR hides exception messages from clients by default (good: no stack traces leak).
/// Room rule violations are meant for the user, so this filter re-throws them as
/// <see cref="HubException"/>, whose message does reach the client.
/// It also does the logging: a wrong card is a user mistake (Debug), anything else is a bug (Error).
/// SignalR's own "failed invoking hub method" log is switched off in appsettings.json,
/// otherwise every user mistake would be logged as an error with a stack trace.
/// </summary>
public sealed class RoomExceptionHubFilter(ILogger<RoomExceptionHubFilter> logger) : IHubFilter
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
            logger.LogDebug("{HubMethod} rejected: {Reason}", invocationContext.HubMethodName, ex.Message);
            throw new HubException(ex.Message);
        }
        catch (Exception ex) when (ex is not HubException)
        {
            logger.LogError(ex, "{HubMethod} failed", invocationContext.HubMethodName);
            throw;
        }
    }
}

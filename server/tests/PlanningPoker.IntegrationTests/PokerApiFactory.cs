using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using PlanningPoker.Api.Hubs;

namespace PlanningPoker.IntegrationTests;

/// <summary>Runs the real app in memory. SignalR clients talk to it through the test server, no ports involved.</summary>
public sealed class PokerApiFactory : WebApplicationFactory<Program>
{
    public HubConnection CreateHubConnection() =>
        new HubConnectionBuilder()
            .WithUrl(new Uri(Server.BaseAddress, PokerHub.Path), options =>
            {
                options.HttpMessageHandlerFactory = _ => Server.CreateHandler();
                // The test server supports long polling only (no real sockets).
                options.Transports = Microsoft.AspNetCore.Http.Connections.HttpTransportType.LongPolling;
            })
            .Build();
}

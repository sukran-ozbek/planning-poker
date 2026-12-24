using Microsoft.AspNetCore.SignalR;
using PlanningPoker.Api.Hubs;
using PlanningPoker.Api.Rooms;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();

builder.Services.Configure<RoomOptions>(builder.Configuration.GetSection(RoomOptions.SectionName));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IRoomCodeGenerator, RoomCodeGenerator>();
builder.Services.AddSingleton<RoomService>();
builder.Services.AddHostedService<RoomCleanupService>();

builder.Services.AddSignalR(options =>
{
    // Every hub message is small (a card, a name); a low limit protects the server.
    options.MaximumReceiveMessageSize = 4 * 1024;
    options.AddFilter<RoomExceptionHubFilter>();
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

// In the Docker image the built Angular app is copied into wwwroot, so one container
// serves the UI, the REST API and the hub from the same origin (no CORS needed).
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapRoomEndpoints();
app.MapHub<PokerHub>(PokerHub.Path);
app.MapHealthChecks("/health");

// Deep links such as /room/abc23def must load the Angular app, not a 404.
app.MapFallbackToFile("index.html");

app.Run();

// Lets the integration tests start the app with WebApplicationFactory<Program>.
public partial class Program;

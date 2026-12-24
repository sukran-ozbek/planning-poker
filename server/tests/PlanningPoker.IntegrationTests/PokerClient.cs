using System.Collections.Concurrent;
using System.Net.Http.Json;
using Microsoft.AspNetCore.SignalR.Client;
using PlanningPoker.Api.Hubs;
using PlanningPoker.Api.Rooms;

namespace PlanningPoker.IntegrationTests;

/// <summary>
/// One browser in a test: a hub connection that records every event it receives,
/// so tests can wait for "Mehmet saw Ayşe vote" without sleeps.
/// </summary>
public sealed class PokerClient : IAsyncDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private readonly ConcurrentQueue<(string Name, object?[] Args)> _events = new();
    private readonly SemaphoreSlim _signal = new(0);

    private PokerClient(HubConnection connection)
    {
        Connection = connection;
        Record(nameof(IPokerClient.ParticipantJoined), typeof(ParticipantInfo));
        Record(nameof(IPokerClient.ParticipantLeft), typeof(string));
        Record(nameof(IPokerClient.VoteStatusChanged), typeof(string), typeof(bool));
        Record(nameof(IPokerClient.VotesRevealed), typeof(RevealResult));
        Record(nameof(IPokerClient.RoundStarted), typeof(int));
    }

    public HubConnection Connection { get; }
    public JoinRoomResponse? Joined { get; private set; }
    public string ParticipantId => Joined!.ParticipantId;

    public static async Task<PokerClient> ConnectAsync(PokerApiFactory factory)
    {
        var client = new PokerClient(factory.CreateHubConnection());
        await client.Connection.StartAsync();
        return client;
    }

    public static async Task<string> CreateRoomAsync(PokerApiFactory factory)
    {
        var response = await factory.CreateClient().PostAsync("/api/rooms", content: null);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreateRoomResponse>())!.Id;
    }

    public async Task<JoinRoomResponse> JoinAsync(string roomId, string name)
    {
        Joined = await Connection.InvokeAsync<JoinRoomResponse>(nameof(PokerHub.JoinRoom), roomId, name);
        return Joined;
    }

    public Task VoteAsync(string? card) => Connection.InvokeAsync(nameof(PokerHub.CastVote), card);
    public Task RevealAsync() => Connection.InvokeAsync(nameof(PokerHub.Reveal));
    public Task StartNewRoundAsync() => Connection.InvokeAsync(nameof(PokerHub.StartNewRound));

    /// <summary>Waits until an event with this name (and matching the predicate) has arrived, and returns its arguments.</summary>
    public async Task<object?[]> WaitForAsync(string eventName, Func<object?[], bool>? match = null)
    {
        using var cts = new CancellationTokenSource(Timeout);
        while (true)
        {
            var found = _events.FirstOrDefault(e => e.Name == eventName && (match is null || match(e.Args)));
            if (found.Name is not null)
            {
                return found.Args;
            }

            try
            {
                await _signal.WaitAsync(cts.Token);
            }
            catch (OperationCanceledException)
            {
                throw new TimeoutException(
                    $"No '{eventName}' event within {Timeout.TotalSeconds}s. Received: {string.Join(", ", _events.Select(e => e.Name))}");
            }
        }
    }

    public IReadOnlyList<string> EventNames => _events.Select(e => e.Name).ToList();

    public async ValueTask DisposeAsync() => await Connection.DisposeAsync();

    private void Record(string name, params Type[] types) =>
        Connection.On(name, types, args =>
        {
            _events.Enqueue((name, args));
            _signal.Release();
            return Task.CompletedTask;
        });
}

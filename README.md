# Planning Poker

[![CI](https://github.com/sukran-ozbek/planning-poker/actions/workflows/ci.yml/badge.svg)](https://github.com/sukran-ozbek/planning-poker/actions/workflows/ci.yml)
![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4)
![SignalR](https://img.shields.io/badge/SignalR-real--time-512BD4)
![Angular 22](https://img.shields.io/badge/Angular-22-DD0031)

A real-time **planning poker** app for Scrum teams. Create a room, share the link, everyone picks a card,
and when the cards are revealed you see the average, the suggested estimate and how the votes are spread.
No accounts and no database: you are in a room in two clicks.

The point of the project is the real-time part done properly: an **ASP.NET Core SignalR** hub with
a strongly typed client, **server-side rules** (a vote stays secret until the reveal), clean
**disconnect and reconnect** handling, and a modern **Angular** client whose state lives in **Signals**.

**Live demo:** https://planning-poker-psi-lake.vercel.app

<!-- Demo GIF: two browser windows voting in the same room. Save it as docs/demo.gif and uncomment:
![Two browsers voting in the same room](docs/demo.gif)
-->

## Features

- **Rooms** with an 8-character code that is easy to read out (no `0/o`, `1/l/i`) and an invite link.
- **Join with a name**, no sign-up. The name is remembered in the browser for next time.
- **Cards**: 0, 1, 2, 3, 5, 8, 13, 21, `?` and ☕. Click a card to play it, click it again to take it back.
- **Live table**: everyone sees who has voted (✓) and who is still thinking, but **not what they played**.
- **Reveal** shows every card, the **average** of the numeric cards, the **suggested card** (closest card,
  ties round up) and a **distribution** bar chart. All numeric cards equal → "Consensus!".
- **New round** clears the table for everyone.
- **Leaving is automatic**: close the tab and you disappear from the table for the others.
- **Reconnect**: after a network drop the client reconnects, rejoins under the same name and puts your
  card back if the round is still open. A "Reconnecting…" badge shows meanwhile.
- **Bounded memory**: rooms empty for 30 minutes are removed by a background service; limits on rooms,
  people per room, name length and hub message size.
- Responsive layout, keyboard and screen reader friendly cards (`aria-pressed`, labels, live regions).

## How it works

```mermaid
sequenceDiagram
    participant A as Ayşe (browser)
    participant H as PokerHub (SignalR)
    participant R as RoomService (in memory)
    participant M as Mehmet (browser)

    A->>H: POST /api/rooms → { id }
    A->>H: JoinRoom(id, "Ayşe")
    H->>R: add participant
    H-->>A: { participantId, room snapshot }
    M->>H: JoinRoom(id, "Mehmet")
    H-->>A: ParticipantJoined(Mehmet)
    M->>H: CastVote("8")
    H-->>A: VoteStatusChanged(Mehmet, true)  — no card value
    A->>H: Reveal()
    H-->>A: VotesRevealed(result)
    H-->>M: VotesRevealed(result)
    M--xH: tab closed
    H->>R: remove participant
    H-->>A: ParticipantLeft(Mehmet)
```

Each room is a SignalR **group**. A connection joins exactly one room, and "leaving" is just the
connection closing, handled in `OnDisconnectedAsync`. The client starts from the snapshot that
`JoinRoom` returns and then applies each event to its signals.

### Hub API

| Client → server | Returns / broadcasts |
| --- | --- |
| `JoinRoom(roomId, name)` | Returns `{ participantId, room }`. Others get `ParticipantJoined(participant)` |
| `CastVote(card \| null)` | Everyone gets `VoteStatusChanged(participantId, hasVoted)` |
| `Reveal()` | Everyone gets `VotesRevealed(result)` with votes, average, suggested card, distribution, consensus |
| `StartNewRound()` | Everyone gets `RoundStarted(round)` |
| *(connection closes)* | Everyone gets `ParticipantLeft(participantId)` |

Rule violations (unknown room, empty name, invalid card, voting after the reveal, full room) come back
as a readable `HubException` message, which the client shows to the user. Anything else stays a generic
error, so no internal details leak.

### REST API

| Method | Route | Description |
| --- | --- | --- |
| POST | `/api/rooms` | Create a room → `201 { "id": "k7m2x9pq" }` |
| GET | `/api/rooms/{id}` | Room summary, or `404` problem details (used to show "Room not found" before connecting) |
| GET | `/api/deck` | The cards |
| GET | `/health` | `Healthy` |

## Run it

With Docker (one container serves the Angular app, the API and the hub on the same origin):

```bash
docker compose up --build
```

Open http://localhost:8080, create a room, and open the invite link in a second browser window.

For development, run the two parts separately (requires the .NET 8 SDK and Node.js 22):

```bash
# terminal 1
cd server
dotnet run --project src/PlanningPoker.Api      # http://localhost:5080

# terminal 2
cd client
npm install
npm start                                       # http://localhost:4200
```

The Angular dev server proxies `/api` and `/hubs` (including WebSockets) to the server, so there is no CORS setup.

## Tests

```bash
cd server && dotnet test
cd client && npm run test:ci
```

- **Server unit tests (49)**: average and rounding, suggested card and ties, distribution order,
  consensus, special cards, voting rules (invalid card, after reveal, after leaving), new round,
  name validation, room limits, unique room codes, idle room cleanup with a fake clock, concurrent votes.
- **Server integration tests (10)**: the real app in memory with real SignalR clients: join and
  broadcast, a vote is broadcast **without its value**, reveal and new round reach everyone, closing a
  connection removes the participant, readable errors, events stay inside their room, REST endpoints.
- **Client tests (17, Vitest)**: card deck (labels, selection, disabled), player list (voted vs. revealed),
  results panel (stats, bars, consensus), and the room store against a fake hub (join, optimistic vote
  and rollback, events, reveal and new round, rejoin after reconnect).

CI runs the server and client jobs on every push and pull request, then builds the Docker image and smoke tests it.

## Project structure

```text
server/
├── src/PlanningPoker.Api
│   ├── Rooms/   Room, Deck, RevealResult, RoomService, cleanup service, REST endpoints
│   └── Hubs/    PokerHub, IPokerClient (typed events), RoomExceptionHubFilter
└── tests/
    ├── PlanningPoker.UnitTests
    └── PlanningPoker.IntegrationTests
client/src/app
├── core/    DTO types, SignalR wrapper (PokerHub), REST client
├── home/    Create or join a room
└── room/    Room page, RoomStore (signals), card deck, player list, results panel
```

## Design decisions

| Decision | Why |
| --- | --- |
| Votes stay on the server until Reveal | If the card value were sent early, anyone could read it in the browser's dev tools. Only `hasVoted` is broadcast. |
| Strongly typed hub (`Hub<IPokerClient>`) | Event names are checked by the compiler instead of being magic strings. |
| In-memory state with a lock per room | A planning session is short-lived; a database would add setup for no benefit. One lock per room keeps rooms independent. |
| Leaving = the connection closing | Covers closing the tab, losing the network and navigating away, with no "leave" button to forget. |
| Rejoin after reconnect | SignalR gives a reconnected client a new connection id, so the client joins again and replays its open vote. |
| Hub filter for errors | User mistakes become readable `HubException` messages and are logged at Debug; real bugs stay hidden from clients and are logged as errors. |
| Store per room page (`providers: [RoomStore]`) | Leaving the page destroys the state and closes the connection; no global state to reset. |
| One Docker image, same origin | The .NET server serves the built Angular files, so WebSockets, the API and the UI share one URL and need no CORS. |

## Out of scope

Database, accounts, Jira integration, vote history. Restarting the server clears all rooms.

## What I learned

- Modelling a real-time feature as hub methods and typed events, and keeping the rules on the server.
- Testing SignalR end to end with `WebApplicationFactory` and the .NET SignalR client, without sleeps.
- Handling disconnects and reconnects deliberately instead of hoping they do not happen.
- Building an Angular client with standalone components, Signals and zoneless change detection,
  and testing it with Vitest and a fake hub.

## License

[MIT](LICENSE)

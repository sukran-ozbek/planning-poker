# Planning Poker

## Goal
A small, production-quality portfolio project built in one day: a real-time planning poker app.
Create a room, join by link, vote, reveal, see the average. Scope is fixed; anything in
"Out of scope" must not be built.

## Stack
- Backend (`/server`): .NET 8, ASP.NET Core Minimal APIs + SignalR (strongly typed hub),
  in-memory room state (ConcurrentDictionary + a lock per room), BackgroundService for cleanup
- Frontend (`/client`): Angular 22 standalone components, Signals, zoneless, Reactive Forms,
  @microsoft/signalr, SCSS
- Tests: xUnit + FluentAssertions (room logic), WebApplicationFactory + SignalR client (hub),
  Vitest via `ng test` (components and the room store with a fake hub)
- GitHub Actions (server, client, Docker smoke test), one Docker image for everything

## Conventions
- Code, comments, commit messages and README in English.
- Small, focused commits using Conventional Commits (feat:, fix:, test:, docs:, ci:, chore:).
- No secrets in the repo.
- Prefer clarity over cleverness; explain non-obvious decisions in short comments.
- Vote values never leave the server before Reveal: events and snapshots only carry `hasVoted`.
- Hub errors meant for the user are `RoomException`s; the hub filter turns them into `HubException`s.
- Hub event and method names live in `IPokerClient` / `PokerHub` (server) and `poker-hub.ts` (client): change both.

## Workflow rules
- Before writing code for a step, state the plan in 3-5 bullets.
- After each step: build, run tests, fix failures, then summarise what changed.
- Never disable or skip a failing test to make the build green.
- Ask before adding a new package.

## Commands
- Server: `cd server && dotnet run --project src/PlanningPoker.Api` → http://localhost:5080
- Client: `cd client && npm start` → http://localhost:4200 (proxies /api and /hubs to :5080)
- Test: `cd server && dotnet test`, `cd client && npm run test:ci`
- Format client: `cd client && npm run format`
- Everything in one container: `docker compose up --build` → http://localhost:8080

## Out of scope
- Database, accounts, Jira integration, vote history

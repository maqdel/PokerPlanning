# Poker Planning

Collaborative Scrum Planning Poker built with React, TypeScript, Vite, ASP.NET Core and SignalR.

## Phase 1 status

The repository contains the application structure, a responsive starter screen, a health endpoint and a basic SignalR hub. Session functionality is intentionally not implemented until the later phases.

## Phase 2 status

The in-memory session manager supports creation and joining of six-digit sessions. The REST API validates normalized names, duplicate names and closed codes. The frontend provides create and join forms and a basic session page. Real-time synchronization and reveal/voting actions remain for later phases.

## Phase 3 status

SignalR session groups are active. A participant may join a group only with valid participant credentials, and session state changes are delivered through `SessionStateUpdated`, `ParticipantJoined`, and `ParticipantLeft`. The frontend tracks Connecting, Connected, Reconnecting and Disconnected states and restores its group identity after automatic reconnection.

## Phase 4 status

Participants can submit or change Fibonacci-style votes during an open round. Secret values are not included in public voting state. Administrators can reveal cards and start a new hand through credential-authorized SignalR actions. Revealed state includes card values and the server-calculated average rounded to the nearest available card value, with exact ties rounded up.

## Phase 5 status

Administrators can end a session through a confirmed administrative action. Ending blocks new joins and votes, broadcasts `SessionEnded`, and retains the six-digit code for 24 hours. A background cleanup service expires active sessions after two hours without activity and removes expired closed-code records.

## Phase 6 status

The responsive interface includes polished home, create and join pages, accessible form states, round and connection indicators, participant cards, private-vote selection, revealed results and a keyboard-dismissible end-session dialog. Reduced-motion preferences are respected.

## Phase 7 status

The MVP is complete and has unit-test, build, lint, HTTP and SignalR smoke coverage. Setup, architecture, runtime commands, Codespaces behavior, test scenarios, limitations and troubleshooting are documented.

## Stack

- Frontend: React 19, TypeScript, Vite, Tailwind CSS, React Router, SignalR and Lucide
- Backend: ASP.NET Core, C#, SignalR and in-memory state
- Environment: GitHub Codespaces and VS Code

No database or external persistence is used.

## Project structure

```text
frontend/       React application
backend/        ASP.NET Core API and SignalR hub
.devcontainer/  Codespaces configuration
.github/        Copilot instructions and prompt
docs/           Requirements documentation
```

## Local development

Prerequisites:

- Node.js 24+
- .NET SDK 10+

Start the backend:

```bash
cd backend
dotnet run
```

Start the frontend in a second terminal:

```bash
cd frontend
npm install
npm run dev
```

Open `http://localhost:5173`.

## Codespaces

The dev container forwards ports 5173 and 5000. Set forwarded port visibility appropriately before sharing the application.

- Frontend: port 5173
- Backend and SignalR: port 5000
- SignalR endpoint: `/hubs/session`
- Health endpoint: `/api/health`

By default the Vite development server proxies `/api` and `/hubs` to `http://127.0.0.1:5000`, so Codespaces guests do not need to call `localhost:5000` in the browser. Set `VITE_API_BASE_URL` only for a separately hosted backend. Configure additional frontend origins with `Cors__AllowedOrigins__0` only when the frontend connects directly to that backend.

Keep forwarded ports private unless they are intentionally shared. Do not expose administrative credentials or secrets in URLs or logs.

## Validation

```bash
cd frontend
npm run build
npm run lint

cd ../backend.Tests
dotnet test

cd ..
dotnet build backend/backend.csproj
```

## Test scenarios

The backend test project covers session creation, normalized names, duplicate joins, unknown and ended codes, credential rejection, reconnection, vote privacy, allowed cards, reveal averages, no-vote behavior, new hands, session ending and cleanup retention.

## API

- `GET /api/health` - backend health
- `POST /api/sessions` - create a session
- `POST /api/sessions/{sessionId}/join` - join a session
- `GET /api/sessions/{sessionId}` - read public session state
- `/hubs/session` - SignalR hub

SignalR actions include `JoinSessionGroup`, `LeaveSessionGroup`, `SubmitVote`, `RevealHand`, `StartNewHand` and `EndSession`.

## Realtime events

- `SessionStateUpdated`
- `ParticipantJoined`
- `ParticipantLeft`
- `VoteSubmitted`
- `HandRevealed`
- `NewHandStarted`
- `SessionEnded`

## Troubleshooting

- If the frontend cannot reach the backend, set `VITE_API_BASE_URL` to the public forwarded backend URL.
- In Codespaces, keep the backend and frontend ports private while credentials are in use.
- If port 5000 or 5173 is already occupied, stop the previous process before restarting.
- Restarting the backend removes all sessions and closed codes.
```

## MVP limitations

Session state, active session codes and closed-session codes will live only in backend memory. Restarting the backend removes all state. A later revision will run with one backend process and will document reconnection and expiration behavior.
# Spades backend

A Cloudflare Worker serves the Unity client over HTTPS and WebSockets. Two SQLite-backed Durable Object classes coordinate matchmaking and live rooms. D1 stores scores, portraits and optional session summaries.

| Component | Responsibility |
|---|---|
| [HTTP routes](src/index.js) | Health checks, JSON validation, leaderboard reads and submissions |
| [MatchQueue](src/online.js) | WebSocket admission and public matchmaking by mode |
| [GameRoom](src/gameRoom.js) | Seat ownership, connection lifecycle, storage and alarms |
| [Room state](src/room.js) and [rules](src/game.js) | Command validation, private views, legal plays, bots and scoring |
| [Score storage](src/matches.js) | Retry-safe writes, portrait selection and top-ten queries |

## API

| Request | Response or effect |
|---|---|
| `GET /health` | Service status independent of D1 |
| `WebSocket /api/online` | Find, create, join or resume a room |
| `GET /api/leaderboard` | Local Classic rankings |
| `GET /api/leaderboard?online=quick` | Server-scored Quick rankings. Use `classic` for online Classic. |
| `POST /api/matches` | A self-reported local Classic result |
| `POST /api/playtests` | An optional [session summary](../docs/PLAYTESTS.md) |

Local Classic submissions include the player name, scores, hand count, outcome, seed, match ID and optional portrait ID. The [validator](src/validation.js) checks the payload. An initial insert returns HTTP 201. An identical retry returns 200 with the original ID. Conflicting scores for that ID return 409.

The online room calculates scores from accepted moves and writes them directly to a separate table. Each ranking groups guests by display name. The [WebSocket handshake](src/online.js) accepts portrait indices 0–35. [Score storage](src/matches.js) adds one for leaderboard IDs 1–36. For older entries with ID 0, Unity derives a consistent portrait from the name. A retried result cannot overwrite a newer portrait.

## Run locally

From the worker directory with Node 24, use the following commands. The configuration template declares the DB, QUEUE and ROOMS bindings.

```sh
npm ci
cp -n wrangler.example.toml wrangler.toml
npm run db:init
npm run dev
```

Set **SpadesServices → SpadesApiClient → Base Url** to the origin printed by Wrangler for local Editor play. The client derives its WebSocket URL from the same origin.

## Automated checks

From `worker/` with Node 24 installed, these checks run locally without a Cloudflare account.

```sh
npm ci
npm test
npm run test:sockets
```


`npm test` runs the [API and SQLite cases](test/api.test.js) and [room simulations](test/online.test.js). `npm run test:sockets` runs the [WebSocket scenario](integration/sockets.js) in workerd with in-memory Durable Objects and a substitute result sink.

The socket test checks that four seven-card hands contain 28 distinct cards, an out-of-turn bid is ignored, and a reconnect returns the original hand. It also exercises a rematch and private-room bot fill. The substitute result sink means a passing socket test does not verify a deployed D1 database.

## Independent deployment

For a separate deployment, log in with `npx wrangler login`, choose a unique Worker name in the ignored local configuration and use `npx wrangler d1 create spades_db` for a new database. Set the existing DB binding’s database ID to the returned ID. An existing installation keeps its database ID.

```sh
npx wrangler whoami
npx wrangler deploy --dry-run
npm run db:init:remote
npm run deploy
```

The [schema](schema.sql) adds missing tables and indexes while preserving scores. All clients in a room use the same deployed HTTPS origin. Cloudflare credentials stay outside the Unity project.

[Multiplayer design](../docs/MULTIPLAYER.md) · [Back to the project](../README.md)

# Spades leaderboard

The Worker binds D1 as `env.DB`. Unity sends public match results over HTTPS. No Cloudflare credentials are needed in the game.

| Request | Behavior |
| --- | --- |
| GET /health | Returns service status without querying D1 |
| GET /api/leaderboard | Returns up to ten names ordered by wins, best score, games played and name |
| POST /api/matches | Validates the result and stores one row per client match ID |

Each submission includes playerName, teamScore, opponentScore, handsPlayed, won, seed and clientMatchId. Identical retries return the original record. A different result with the same ID returns HTTP 409. See [validation.js](src/validation.js) for field limits and [api.test.js](test/api.test.js) for examples.

## Trust and retries

Anyone can submit a fabricated result that passes the field checks. The Worker receives a summary and has no independent record of the plays. A new match ID counts separately even if the scores are identical. See the [demo scope](../README.md) for production considerations.

[Routing](src/index.js) handles HTTP and passes validated values to [D1 storage](src/matches.js). A unique match ID lets D1 decide which concurrent insert wins. The first insert returns 201. If the response is lost, an identical retry returns 200 with the original row ID.

## Local development

Use Node.js 24. Run these commands inside the worker directory.

```sh
npm test
npm ci
# First setup only. Skip this copy if you already have wrangler.toml.
cp -n wrangler.example.toml wrangler.toml
npm run db:init
npm run dev
```

The tests use Node's SQLite module. The development server uses a local D1 database. Check both endpoints with the address printed by Wrangler.

## Deploy a separate instance

1. Run `npx wrangler login` and confirm the destination with `npx wrangler whoami`.
2. Run `npx wrangler d1 create spades_db` once. Copy [wrangler.example.toml](wrangler.example.toml) to `wrangler.toml` if needed. Set `database_id` in the local copy to your own database ID. Keep the binding named DB and avoid adding a second binding.
3. Check the account and database ID before running `npm run db:init:remote` and `npm run deploy`.
4. Open /api/leaderboard on the deployed URL. An empty database returns `{"entries":[]}`.
5. In Unity, set Base Url on SpadesServices → SpadesApiClient to the HTTPS origin. Update the SetBaseUrl call in [SpadesSceneBuilder.cs](../Assets/Spades/Scripts/Editor/SpadesSceneBuilder.cs) if regenerating the scene.

## Optional playtest collection

Apply schema.sql to the test database and deploy the updated Worker before enabling **Record Playtests** on SpadesGameController for a consenting group. It defaults to off. Use a separate test origin. Classic leaderboard uploads are independent.

POST /api/playtests accepts a random per-launch session ID and per-match ID, mode, outcome, timing, timeout count and immediate rematch flag. The payload excludes names, seeds and device identity. Starts and terminal snapshots share a row. Menu exit during play records abandonment. A killed app or dropped packet may leave an unresolved start. No public analytics read route is exposed.

From this directory, run the aggregate report with authorized Wrangler access. Use --local for a local test database.

```sh
npx wrangler d1 execute spades_db --remote --command "SELECT * FROM playtests" --json | node report.js
```

Home-screen selection starts a match. Share includes rematches. Completion uses all observed starts. Replay uses completed matches. Duration uses completed matches only. Timing uses scaled game time, excluding app pause. First action and first card exclude automation. First bid measures time in the first manually answered bid prompt. A missing observation is −1. The report ignores missing timings and reports unresolved starts separately. The endpoint is unauthenticated, so use controlled sessions for decisions.

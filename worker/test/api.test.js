import test from "node:test";
import assert from "node:assert/strict";
import { DatabaseSync } from "node:sqlite";
import { readFileSync } from "node:fs";
import worker from "../src/index.js";

function client(t) {
  const db = new DatabaseSync(":memory:");
  t.after(() => db.close());
  db.exec(readFileSync(new URL("../schema.sql", import.meta.url), "utf8"));
  // D1 uses numbered placeholders. The queries bind each position in order.
  const DB = {
    batch: rows => rows.map(row => row.run()),
    prepare(sql) {
      const stmt = db.prepare(sql.replace(/\?\d+/g, "?"));
      return {
        all: () => ({ results: stmt.all() }),
        bind: (...values) => ({
          first: () => stmt.get(...values),
          run() {
            const { changes, lastInsertRowid } = stmt.run(...values);
            return { meta: { changes, last_row_id: lastInsertRowid } };
          },
        }),
      };
    },
  };
  const send = (body, route = "matches") => {
    const request = body
      ? new Request("https://example.test/api/" + route, {
          method: "POST", headers: { "Content-Type": "application/json" },
          body: JSON.stringify(body),
        })
      : new Request("https://example.test/api/leaderboard");
    return worker.fetch(request, { DB });
  };
  send.db = db;
  return send;
}

const match = { playerName: "Alex", teamScore: 261, opponentScore: 201,
  handsPlayed: 5, won: true, seed: -42, clientMatchId: "game-1" };

test("a retry returns the original ID and never adds a second win", async t => {
  const send = client(t);
  const original = await send(match);
  assert.equal(original.status, 201);
  const retry = await send(match);
  assert.equal(retry.status, 200);
  assert.deepEqual(await retry.json(), await original.json());
  assert.equal((await send({ ...match, teamScore: 260 })).status, 409);
  assert.equal((await (await send()).json()).entries[0].matchesPlayed, 1);
});

test("invalid and incomplete results leave the table empty", async t => {
  const send = client(t);
  for (const change of [{ teamScore: 240 }, { opponentScore: 261 }, { won: false },
    { playerName: "<script>" }, { avatarId: 37 }, { avatarId: -1 }, { avatarId: 1.5 }, { seed: 2 ** 31 }, { clientMatchId: "" },
    { clientMatchId: "a".repeat(65) }, { handsPlayed: "5" }]) {
    assert.equal((await send({ ...match, ...change })).status, 400);
  }
  assert.deepEqual(await (await send()).json(), { entries: [] });
});

test("top ten sorts by wins before best score and includes losses in averages", async t => {
  const send = client(t);
  for (let i = 0; i < 12; i++) {
    assert.equal((await send({ ...match, playerName: "Bot" + i, teamScore: 270 + i,
      clientMatchId: "b" + i })).status, 201);
  }
  await send({ ...match, avatarId: 1 });
  await send({ ...match, avatarId: 36, clientMatchId: "game-2" });
  await send({ ...match, avatarId: 1 });
  await send({ ...match, teamScore: 150, opponentScore: 260, won: false, clientMatchId: "game-3" });
  const { entries } = await (await send()).json();
  assert.equal(entries.length, 10);
  assert.deepEqual(entries[0], { playerName: "Alex", avatarId: 36, wins: 2, matchesPlayed: 3,
    bestScore: 261, avgScore: 224 });
  assert.equal(entries[1].avatarId, 0);
  assert.equal(entries[1].playerName, "Bot11");
});

test("distinct match IDs count separately even with identical self-reported scores", async t => {
  const send = client(t);
  assert.equal((await send(match)).status, 201);
  assert.equal((await send({ ...match, clientMatchId: "game-2" })).status, 201);
  const { entries } = await (await send()).json();
  assert.equal(entries.length, 1);
  assert.equal(entries[0].matchesPlayed, 2);
  assert.equal(entries[0].wins, 2);
});

const sample = { matchId: "a".repeat(32), sessionId: "b".repeat(32), mode: "quick",
  outcome: "started", durationMs: 0, firstActionMs: -1, firstBidMs: -1, firstCardMs: -1, timeouts: 0, rematch: false };

test("playtests reject names, invalid times, premature rematches and unknown modes", async t => {
  const send = client(t);
  for (const invalid of [{ playerName: "Alex" }, { firstCardMs: 4 }, { durationMs: -1 },
    { rematch: true }, { mode: "unknown" }, { timeouts: 0.5 }]) {
    assert.equal((await send({ ...sample, ...invalid }, "playtests")).status, 400);
  }
  assert.equal(send.db.prepare("SELECT COUNT(*) AS n FROM playtests").get().n, 0);
});

test("rematch survives duplicate and out-of-order playtest packets without affecting rankings", async t => {
  const send = client(t);
  const end = { ...sample, durationMs: 70000, outcome: "complete", firstBidMs: 3000, firstCardMs: 9000 };
  for (const body of [end, sample, { ...end, rematch: true }, end, { ...end, outcome: "abandoned" }])
    assert.equal((await send(body, "playtests")).status, 200);
  const rows = send.db.prepare("SELECT * FROM playtests").all();
  assert.equal(rows.length, 1);
  assert.equal(rows[0].rematch, 1);
  assert.equal(rows[0].outcome, "complete");
  assert.deepEqual((await (await send()).json()).entries, []);
});

test("explicit menu exit closes an open playtest", async t => {
  const send = client(t);
  await send(sample, "playtests");
  await send({ ...sample, outcome: "abandoned", timeouts: 1, durationMs: 10000 }, "playtests");
  assert.equal(send.db.prepare("SELECT outcome FROM playtests").get().outcome, "abandoned");
});

import { summarize } from "../src/report.js";

test("reports separate incomplete packets and exclude automated choices from timing", () => {
  const [classic, quick] = summarize([{ results: [sample,
    { ...sample, outcome: "complete", durationMs: 12000, rematch: 1, firstBidMs: 4100 },
    { ...sample, outcome: "complete", durationMs: 8000 },
    { ...sample, outcome: "abandoned" }] }]);
  assert.equal(classic.replayPct, null);
  assert.equal(quick.medianDurationMs, 10000);
  assert.equal(quick.medianBidMs, 4100);
  assert.equal(quick.completionPct, 50);
  assert.equal(quick.replayPct, 50);
  assert.equal(quick.unresolved, 1);
  assert.equal(quick.abandoned, 1);
});

const fields = ["matchId", "sessionId", "mode", "outcome", "durationMs", "firstBidMs",
  "firstActionMs", "firstCardMs", "timeouts", "rematch"];
const id = s => typeof s === "string" && /^[a-f0-9]{32}$/.test(s);
const bounded = (n, min, max) => Number.isInteger(n) && n >= min && n <= max;

export function validSample(s) {
  return s && Object.keys(s).every(k => fields.includes(k)) && id(s.sessionId) && id(s.matchId)
    && ["quick", "classic"].includes(s.mode)
    && ["started", "complete", "abandoned"].includes(s.outcome)
    && typeof s.rematch === "boolean" && (!s.rematch || s.outcome === "complete")
    && bounded(s.durationMs, 0, 86400000) && bounded(s.timeouts, 0, 10000)
    && bounded(s.firstActionMs, -1, s.durationMs)
    && bounded(s.firstBidMs, -1, 60000) && bounded(s.firstCardMs, -1, s.durationMs)
    && (s.outcome !== "started" || (s.durationMs === 0 && s.timeouts === 0
      && s.firstActionMs === -1 && s.firstBidMs === -1 && s.firstCardMs === -1));
}

// A terminal snapshot can arrive before its start. Only a rematch can advance a completion.
export async function saveSample(db, s) {
  await db.prepare(`INSERT INTO playtests
      (matchId, sessionId, mode, outcome, durationMs, firstBidMs, firstActionMs, firstCardMs, timeouts, rematch)
      VALUES (?1,?2,?3,?4,?5,?6,?7,?8,?9,?10)
      ON CONFLICT(matchId) DO UPDATE SET
        outcome = excluded.outcome, durationMs = excluded.durationMs,
        firstBidMs = excluded.firstBidMs, firstActionMs = excluded.firstActionMs, firstCardMs = excluded.firstCardMs,
        timeouts = excluded.timeouts, rematch = excluded.rematch
      WHERE sessionId = excluded.sessionId AND mode = excluded.mode AND
        (outcome = 'started' OR (outcome = 'complete' AND excluded.outcome = 'complete'
          AND rematch = 0 AND excluded.rematch = 1))`)
    .bind(...fields.map(k => k === "rematch" ? Number(s[k]) : s[k])).run();
}

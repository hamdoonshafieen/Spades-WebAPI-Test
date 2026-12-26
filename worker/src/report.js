// Accept either Wrangler's JSON envelope or an array of rows.
export function summarize(input) {
  const rows = input.flatMap(entry => entry.results ?? [entry]);
  const median = values => {
    const sorted = values.filter(n => n >= 0).sort((a,b) => a - b);
    if (!sorted.length) return null;
    const mid = Math.floor(sorted.length / 2);
    return sorted.length % 2 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2;
  };
  const pct = (count, total) => total ? Math.round(1000 * count / total) / 10 : null;
  return ["classic", "quick"].map(mode => {
    const starts = rows.filter(r => r.mode === mode);
    const closed = starts.filter(r => r.outcome !== "started");
    const done = closed.filter(r => r.outcome === "complete");
    return {
      mode, sessions: new Set(starts.map(r => r.sessionId)).size,
      starts: starts.length, sharePct: pct(starts.length, rows.length),
      completed: done.length, abandoned: closed.length - done.length,
      unresolved: starts.length - closed.length,
      completionPct: pct(done.length, starts.length),
      replayPct: pct(done.filter(r => r.rematch).length, done.length),
      medianDurationMs: median(done.map(r => r.durationMs)),
      medianFirstActionMs: median(closed.map(r => r.firstActionMs)),
      medianBidMs: median(closed.map(r => r.firstBidMs)),
      medianFirstCardMs: median(closed.map(r => r.firstCardMs)),
      timeoutsPerClosedMatch: closed.length
        ? closed.reduce((sum, r) => sum + r.timeouts, 0) / closed.length : null,
    };
  });
}

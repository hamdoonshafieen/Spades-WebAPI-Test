/** Rank the ten leading display names across all recorded matches. */
export async function leaderboard(db) {
  const stmt = db.prepare(`
    SELECT
      player_name AS playerName,
      SUM(won) AS wins,
      COUNT(*) AS matchesPlayed,
      MAX(team_score) AS bestScore,
      ROUND(AVG(team_score), 1) AS avgScore
    FROM matches
    GROUP BY player_name
    ORDER BY wins DESC, bestScore DESC, matchesPlayed ASC, player_name ASC
    LIMIT 10
  `);
  const { results } = await stmt.all();
  return results ?? [];
}

/**
 * Store a validated result. The unique index arbitrates simultaneous retries.
 * Return null if another payload already owns this ID.
 */
export async function saveMatch(db, m) {
  const result = await db.prepare(
    `INSERT INTO matches (player_name, team_score, opponent_score, hands_played, won, seed, client_match_id)
     VALUES (?1, ?2, ?3, ?4, ?5, ?6, ?7) ON CONFLICT(client_match_id) DO NOTHING`
  )
    .bind(
      m.playerName,
      m.teamScore,
      m.opponentScore,
      m.handsPlayed,
      m.won,
      m.seed,
      m.clientMatchId
    )
    .run();

  if (result.meta.changes === 1) {
    return { id: result.meta.last_row_id, created: true };
  }

  // The first response may have been lost after D1 committed the insert.
  const previous = await db.prepare(
    `SELECT id FROM matches WHERE client_match_id = ?1 AND player_name = ?2
     AND team_score = ?3 AND opponent_score = ?4 AND hands_played = ?5
     AND won = ?6 AND seed = ?7`
  ).bind(m.clientMatchId, m.playerName, m.teamScore, m.opponentScore,
         m.handsPlayed, m.won, m.seed).first();
  return previous ? { id: previous.id, created: false } : null;
}

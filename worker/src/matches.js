// Run immediately after a score insert in the same D1 batch. A duplicate
// score changes zero rows, so retrying it cannot revert a newer portrait.
function portraitStatement(db, board, player, avatarId) {
  return db.prepare(`INSERT INTO player_portraits(board, player, avatar_id)
    SELECT ?, ?, ? WHERE changes() = 1
    ON CONFLICT(board, player) DO UPDATE SET avatar_id = excluded.avatar_id`)
    .bind(board, player, avatarId);
}

/** Rank the ten leading display names across all recorded matches. */
export async function leaderboard(db) {
  const stmt = db.prepare(`
    SELECT
      player_name AS playerName, COALESCE(MAX(avatar_id), 0) AS avatarId,
      SUM(won) AS wins,
      COUNT(*) AS matchesPlayed,
      MAX(team_score) AS bestScore,
      ROUND(AVG(team_score), 1) AS avgScore
    FROM matches LEFT JOIN player_portraits ON board = 'local' AND player = player_name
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
  const insert = db.prepare(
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
    );
  const result = m.avatarId
    ? (await db.batch([insert, portraitStatement(db, "local", m.playerName, m.avatarId)]))[0]
    : await insert.run();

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

// A completed room writes human seats and portraits in one transaction.
export async function saveOnline(db, game) {
  const mode = game.quick ? "quick" : "classic";
  const insert = db.prepare(`
    INSERT OR IGNORE INTO online_results(match_id, seat, mode, name, score, won)
    VALUES (?, ?, ?, ?, ?, ?)
  `);
  const rows = [];
  game.players.forEach((player, seat) => {
    if (!player.token) return;
    const team = seat % 2;
    rows.push(insert.bind(game.match, seat, mode, player.name, game.scores[team], Number(game.winner === team)));
    rows.push(portraitStatement(db, mode, player.name, player.avatar + 1));
  });
  if (rows.length) await db.batch(rows);
}

export async function onlineRanks(db, mode) {
  const { results } = await db.prepare(`
    SELECT name AS playerName, SUM(won) AS wins, COUNT(*) AS matchesPlayed,
           MAX(score) AS bestScore, AVG(score) AS averageScore,
           COALESCE(MAX(avatar_id), 0) AS avatarId
    FROM online_results
    LEFT JOIN player_portraits ON board = mode AND player = name
    WHERE mode = ?
    GROUP BY name
    ORDER BY wins DESC, bestScore DESC, matchesPlayed DESC, name
    LIMIT 10
  `).bind(mode).all();
  return results;
}

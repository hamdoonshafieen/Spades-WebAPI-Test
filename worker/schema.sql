CREATE TABLE IF NOT EXISTS matches (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    player_name TEXT NOT NULL,
    team_score INTEGER NOT NULL,
    opponent_score INTEGER NOT NULL,
    hands_played INTEGER NOT NULL,
    won INTEGER NOT NULL CHECK (won IN (0, 1)),
    seed INTEGER NOT NULL,
    client_match_id TEXT UNIQUE,
    created_at TEXT NOT NULL DEFAULT (datetime('now'))
);

CREATE INDEX IF NOT EXISTS idx_matches_player_won ON matches(player_name, won);
CREATE INDEX IF NOT EXISTS idx_matches_created_at ON matches(created_at DESC);

CREATE TABLE IF NOT EXISTS playtests (
    matchId TEXT PRIMARY KEY,
    sessionId TEXT NOT NULL,
    mode TEXT NOT NULL CHECK (mode IN ('classic', 'quick')),
    outcome TEXT NOT NULL CHECK (outcome IN ('started','complete','abandoned')),
    durationMs INTEGER NOT NULL,
    firstBidMs INTEGER NOT NULL,
    firstActionMs INTEGER NOT NULL,
    firstCardMs INTEGER NOT NULL,
    timeouts INTEGER NOT NULL,
    rematch INTEGER NOT NULL CHECK (rematch IN (0,1)),
    createdAt TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- Written exclusively by the authoritative room, never by POST /api/matches.
CREATE TABLE IF NOT EXISTS online_results (
  match_id TEXT NOT NULL,
  seat INTEGER NOT NULL,
  mode TEXT NOT NULL,
  name TEXT NOT NULL,
  score INTEGER NOT NULL,
  won INTEGER NOT NULL,
  PRIMARY KEY(match_id,seat)
);

-- Latest selected portrait per leaderboard and display name.
CREATE TABLE IF NOT EXISTS player_portraits (
  board TEXT NOT NULL,
  player TEXT NOT NULL,
  avatar_id INTEGER NOT NULL CHECK (avatar_id BETWEEN 1 AND 36),
  PRIMARY KEY(board, player)
);

const NAME_PATTERN = /^[a-zA-Z0-9 _\-]{2,20}$/;

export function validateMatchPayload(payload) {
  if (!payload || typeof payload !== "object") {
    return { ok: false, error: "Request body must be a JSON object." };
  }

  const playerName = typeof payload.playerName === "string" ? payload.playerName.trim() : "";
  if (!NAME_PATTERN.test(playerName)) {
    return {
      ok: false,
      error: "playerName must be 2-20 characters (letters, numbers, spaces, _ or -).",
    };
  }

  const avatarId = payload.avatarId ?? 0;
  if (!Number.isInteger(avatarId) || avatarId < 0 || avatarId > 36) {
    return { ok: false, error: "Invalid avatarId." };
  }
  const teamScore = payload.teamScore;
  const opponentScore = payload.opponentScore;
  const handsPlayed = payload.handsPlayed;
  const won = payload.won;
  const seed = payload.seed ?? 0;
  const clientMatchId = payload.clientMatchId;
  if (typeof clientMatchId !== "string" || !/^[a-zA-Z0-9_-]{1,64}$/.test(clientMatchId)) {
    return { ok: false, error: "A valid clientMatchId is required." };
  }

  if (!Number.isInteger(teamScore) || teamScore < -1000 || teamScore > 2000) {
    return { ok: false, error: "teamScore must be an integer between -1000 and 2000." };
  }
  if (!Number.isInteger(opponentScore) || opponentScore < -1000 || opponentScore > 2000) {
    return { ok: false, error: "opponentScore must be an integer between -1000 and 2000." };
  }
  if (!Number.isInteger(handsPlayed) || handsPlayed < 1 || handsPlayed > 50) {
    return { ok: false, error: "handsPlayed must be an integer between 1 and 50." };
  }
  if (typeof won !== "boolean") {
    return { ok: false, error: "won must be a boolean." };
  }
  if (Math.max(teamScore, opponentScore) < 250) {
    return { ok: false, error: "A completed match requires a score of at least 250." };
  }
  if (teamScore === opponentScore) {
    return { ok: false, error: "Completed matches cannot end in a tie." };
  }
  if ((won && teamScore < opponentScore) || (!won && teamScore > opponentScore)) {
    return { ok: false, error: "won flag does not match teamScore vs opponentScore." };
  }
  if (!Number.isInteger(seed) || seed < -2147483648 || seed > 2147483647) {
    return { ok: false, error: "seed must be a signed 32-bit integer." };
  }

  return {
    ok: true,
    value: {
      playerName,
      teamScore,
      opponentScore,
      handsPlayed,
      won: won ? 1 : 0,
      seed,
      avatarId,
      clientMatchId,
    },
  };
}

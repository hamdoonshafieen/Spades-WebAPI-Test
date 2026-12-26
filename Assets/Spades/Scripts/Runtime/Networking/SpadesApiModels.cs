using System;

namespace Spades.Runtime
{
    [Serializable]
    public sealed class MatchSubmissionRequest
    {
        public string playerName;
        public int avatarId; // 1-based atlas ID, zero for legacy scores.
        public int teamScore;
        public int opponentScore;
        public int handsPlayed;
        public bool won;
        public int seed;
        public string clientMatchId;
    }

    [Serializable]
    public sealed class MatchSubmissionResponse
    {
        public bool ok;
        public int id;
        public string error;
    }

    [Serializable]
    public sealed class LeaderboardEntryDto
    {
        public string playerName;
        public int avatarId; // 1-based atlas ID, zero for legacy scores.
        public int wins;
        public int matchesPlayed;
        public int bestScore;
        public float avgScore;
    }

    [Serializable]
    public sealed class LeaderboardResponse
    {
        public LeaderboardEntryDto[] entries;
        public string error;
    }

    [Serializable]
    public sealed class ApiErrorResponse
    {
        public string error;
    }
}

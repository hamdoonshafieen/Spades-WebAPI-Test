using System;

namespace Spades.Runtime
{
    // Only the current result may update the shared result panel.
    internal sealed class MatchSubmissionService
    {
        private readonly SpadesApiClient _apiClient;
        private readonly ResultView _resultView;
        private MatchSubmissionRequest _pendingSubmission;

        public MatchSubmissionService(SpadesApiClient api, ResultView result)
        {
            _apiClient = api;
            _resultView = result;
        }

        public void Clear() => _pendingSubmission = null;

        public void Prepare(string name, int seed, int myScore, int oppScore, int hands, bool playerWon, int avatarIndex)
        {
            _pendingSubmission = new MatchSubmissionRequest
            {
                playerName = name,
                avatarId = avatarIndex + 1,
                teamScore = myScore,
                opponentScore = oppScore,
                handsPlayed = hands,
                won = playerWon,
                seed = seed,
                clientMatchId = $"{seed}-{DateTime.UtcNow.Ticks}"
            };
        }

        public void Submit()
        {
            if (_pendingSubmission == null || _apiClient == null || !_apiClient.IsConfigured)
            {
                _resultView.SetUploadStatus("Offline game. Result not uploaded.", false);
                return;
            }

            _resultView.SetUploadStatus("Saving result...", false);
            // A response can arrive after another match has replaced the result screen.
            var submission = _pendingSubmission;
            _apiClient.SubmitMatch(submission,
                _ => { if (submission == _pendingSubmission) _resultView.SetUploadStatus("Saved to leaderboard!", false); },
                err => { if (submission == _pendingSubmission) _resultView.SetUploadStatus($"Upload failed: {err}", true); });
        }

    }
}

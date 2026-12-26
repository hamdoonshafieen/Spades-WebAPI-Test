using System;
using Spades.Core;

namespace Spades.Runtime
{
    internal sealed class MatchResultPresenter
    {
        private readonly MatchSubmissionService _submission;
        private readonly ResultView _resultView;
        private readonly SpadesGameEngine _engine;
        private readonly TableEffects _effects;
        private readonly SpadesAudio _audio;
        private readonly Action<GameModeConfig> _startMatch;
        private readonly Action _returnToMenu;

        public MatchResultPresenter(ResultView resultView, SpadesApiClient apiClient, SpadesGameEngine engine,
                TableEffects effects, SpadesAudio audio, Action<GameModeConfig> startMatch,
                Action returnToMenu)
        {
            _resultView = resultView;
            _engine = engine;
            _effects = effects;
            _audio = audio;
            _startMatch = startMatch;
            _returnToMenu = returnToMenu;
            _submission = new MatchSubmissionService(apiClient, _resultView);
        }

        public void Hide()
        {
            _submission.Clear();
            _resultView.Hide();
        }

        public void Show(int winningTeam, GameModeConfig mode, string playerName, int avatarIndex)
        {
            bool playerWon = winningTeam == 0;
            if (winningTeam != MatchConfig.Draw) _audio.Play(playerWon ? SpadesSfx.MatchWin : SpadesSfx.MatchLose);

            int myScore = _engine.State.TeamScores[0].Score;
            int oppScore = _engine.State.TeamScores[1].Score;
            int hands = _engine.State.HandNumber;

            var last = _engine.State.HandHistory[hands - 1];
            bool ranked = !mode.Quick && mode.ClassicTarget == SpadesConstants.DefaultWinningScore;
            if (ranked)
                _submission.Prepare(playerName, _engine.Config.InitialSeed, myScore, oppScore, hands, playerWon, avatarIndex);

            _resultView.Show(
                playerWon,
                myScore,
                oppScore,
                last,
                onPlayAgain: () => _startMatch(mode),
                onMenu: _returnToMenu,
                onRetryUpload: _submission.Submit);

            if (playerWon)
                _effects.Celebrate();
            if (!ranked)
                _resultView.SetUploadStatus(mode.Quick ? "Quick Spades   /   Unranked" : "Custom target   /   Unranked", false);
            else
                _submission.Submit();
        }
    }
}

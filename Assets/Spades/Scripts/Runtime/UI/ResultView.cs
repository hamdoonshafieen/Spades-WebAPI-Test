using System;
using static Spades.Runtime.MatchUI;
using Spades.Core;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Spades.Runtime
{
    /// <summary>
    /// End-of-match result overlay with score summary, upload status, rematch, and menu actions.
    /// </summary>
    public sealed class ResultView : MonoBehaviour
    {
        [SerializeField] private RectTransform _panel;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _scoreText;
        [SerializeField] private Text _statusText;
        [SerializeField] private Button _playAgainButton;
        [SerializeField] private Button _menuButton;
        [SerializeField] private Button _retryUploadButton;

        private Action _onPlayAgain;
        private Action _onMenu;
        private Action _onRetryUpload;

        private readonly Text[,] _stats = new Text[2,6];
        private RectTransform _medal;
        private Text _margin, _hand;

        private void Build()
        {
            Place(_panel,0,0,930,1220);
            _medal = Tile(_panel,"Emblem",0,560,60,60,Gold,TableSkin.Style.Medal);
            Place(_titleText,0,408,820,118);
            _titleText.fontSize = 84;
            _margin = Label(_scoreText,_panel,"",0,327,800,28,Mist);
            _scoreText.gameObject.SetActive(false);
            _hand = Label(_scoreText,_panel,"",0,40,800,23,Gold);
            string[] labels = { "Tricks / bid", "Contract", "Nil", "Bag penalty", "Hand total" };
            for (int i=0;i<labels.Length;i++)
            {
                var row = Tile(_panel,labels[i],0,-18-i*56,804,50,i==4 ? Gold : Ink);
                Label(_scoreText,row,labels[i],0,0,300,23,Mist);
                for (int side=0;side<2;side++)
                    _stats[side,i+1] = Label(_scoreText,row,"",side==0 ? -208 : 208,0,204,26,Color.white);
            }
            for (int side=0;side<2;side++)
            {
                Color tint = side==0 ? Mint : Coral;
                var tile = Tile(_panel,"Score",side==0 ? -208 : 208,187,388,192,tint);
                Label(_scoreText,tile,side==0 ? "YOUR TEAM" : "RIVALS",0,54,320,25,tint);
                _stats[side,0] = Label(_scoreText,tile,"",0,-22,352,90,Color.white);
            }
            Place(_statusText,0,-316,816,78);
            _statusText.supportRichText = false;
            _statusText.resizeTextForBestFit = true;
            _statusText.resizeTextMaxSize = 23;
            Place(_retryUploadButton,0,-397,366,70);
            Place(_playAgainButton,-149,-510,512,106);
            Place(_menuButton,267,-510,266,106);
        }

        private void SetTeam(int side, int score, TeamHandScoreBreakdown team)
        {
            var number = _stats[side,0];
            number.text = score.ToString();
            Reveal(number.transform.parent,.17f+side*.07f);
            _stats[side,1].text = $"{team.ContractTricks} / {team.ContractBid}";
            _stats[side,2].text = team.ContractPoints.ToString("+0;-0;0");
            _stats[side,3].text = team.NilPoints.ToString("+0;-0;0");
            _stats[side,4].text = (-team.BagPenaltyPoints).ToString();
            _stats[side,5].text = team.NetPoints.ToString("+0;-0;0");
            _stats[side,5].color = team.NetPoints < 0 ? Coral : Mint;
        }

        private void Awake()
        {
            _playAgainButton.onClick.AddListener(() => _onPlayAgain?.Invoke());
            _menuButton.onClick.AddListener(() => _onMenu?.Invoke());
            if (_retryUploadButton != null)
                _retryUploadButton.onClick.AddListener(() => _onRetryUpload?.Invoke());
        }

        private void OnDisable() => _panel.DOKill();
        private void OnDestroy() => _panel.DOKill();

        public void Show(
            bool playerWon,
            int playerScore,
            int opponentScore,
            HandResult last,
            Action onPlayAgain,
            Action onMenu,
            Action onRetryUpload)
        {
            _onPlayAgain = onPlayAgain;
            _onMenu = onMenu;
            _onRetryUpload = onRetryUpload;

            gameObject.SetActive(true);
            if (_medal == null) Build();
            bool draw = last.WinningTeam == MatchConfig.Draw;
            Color tint = draw ? Mint : playerWon ? Gold : Coral;
            _medal.GetComponent<Image>().color = tint;
            _medal.GetComponent<TableSkin>().Configure(TableSkin.Style.Medal,null,draw ? 2 : playerWon ? 0 : 1);
            _titleText.text = draw ? "DRAW" : playerWon ? "VICTORY!" : "DEFEAT";
            _titleText.color = tint;
            int gap = Mathf.Abs(playerScore-opponentScore);
            _margin.text = draw ? "Level on points" :
                (playerWon ? "You won by " : "Rivals won by ") + gap + (gap==1 ? " point" : " points");
            _hand.text = $"FINAL HAND    /    {last.HandNumber}";
            SetTeam(0,playerScore,last.Team0);
            SetTeam(1,opponentScore,last.Team1);
            SetUploadStatus(string.Empty,false);
            Reveal(_panel);
            Reveal(_titleText.transform,.08f,playerWon ? .45f : 1.12f);
            _medal.DOKill();
            _medal.localScale = Vector3.one;
            _medal.localRotation = Quaternion.Euler(0,0,playerWon ? -24 : 12);
            var reveal = DOTween.Sequence().SetTarget(_medal).SetLink(gameObject,LinkBehaviour.KillOnDisable);
            reveal.Append(_medal.DOScale(3.2f,.46f).SetEase(playerWon ? Ease.OutBack : Ease.OutCubic));
            reveal.Join(_medal.DOLocalRotate(Vector3.zero,.4f));
            if (playerWon) reveal.Append(_medal.DOScale(3.45f,.34f).SetLoops(2,LoopType.Yoyo));
        }

        public void SetUploadStatus(string message, bool showRetry)
        {
            if (_statusText != null)
                _statusText.text = message;
            if (_retryUploadButton != null)
                _retryUploadButton.gameObject.SetActive(showRetry);
        }

        public void Hide()
        {
            _panel.DOKill();
            gameObject.SetActive(false);
        }
    }
}

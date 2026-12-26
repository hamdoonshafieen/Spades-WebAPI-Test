using Spades.Core;
using static Spades.Runtime.MatchUI;
using System;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Spades.Runtime
{
    // Reuse the scene's button skin and font. Build once for both the saved scene
    // and regenerated scenes, without adding another set of prefab references.
    internal sealed class OnlineLobby
    {
        private readonly GameObject _overlay, _options;
        private readonly Text _title, _detail;
        private readonly Button _fast, _classic;
        private readonly RectTransform _sheet;
        private readonly RectTransform[] _seats = new RectTransform[4];
        private readonly Button _start;
        private readonly InputField _code;
        private readonly Font _font;
        private readonly Button _template;
        private bool _quick = true;
        private float _deadline;
        private string _waiting;
        private int _seconds;
        public event Action<bool,string,string> Connect;
        public event Action Start, Cancel;

        public OnlineLobby(Button sound, InputField name, Transform parent, LeaderboardView leaderboard)
        {
            _template = sound;
            _font = sound.GetComponentInChildren<Text>().font;
            var soundRect = (RectTransform)sound.transform;
            soundRect.anchoredPosition = new Vector2(188,soundRect.anchoredPosition.y);
            var online = ButtonAt(sound.transform.parent,"PLAY ONLINE",-188,soundRect.anchoredPosition.y,350,Open);
            online.GetComponentInChildren<Text>().color = new Color32(101,247,210,255);
            name.onValueChanged.AddListener(value => online.interactable = value.Trim().Length >= 2);
            online.interactable = name.text.Trim().Length >= 2;

            var shade = Rect(parent,"Online Lobby",0,0,0,0);
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = Vector2.one;
            shade.gameObject.AddComponent<Image>().color = new Color32(5,15,31,248);
            _overlay = shade.gameObject;
            _sheet = Tile(shade,"Multiplayer",0,0,924,1230,Gold,TableSkin.Style.Sheet);
            _title = Label(_sheet,"PLAY ONLINE",493,52,820);
            _detail = Label(_sheet,"",245,27,802);
            _detail.color = Mist;
            _detail.resizeTextForBestFit = true;
            _detail.resizeTextMaxSize = 27;
            _detail.supportRichText = false;
            _options = Rect(_sheet,"Options",0,0,840,1080).gameObject;
            var root = _options.transform;
            _fast = ButtonAt(root,"QUICK",-199,354,378,() => { _quick=true; Mode(); });
            _classic = ButtonAt(root,"CLASSIC",199,354,378,() => { _quick=false; Mode(); });
            ButtonAt(root,"FIND MATCH",0,139,774,() => Connect?.Invoke(_quick,"find",""),true);
            Label(root,"PRIVATE TABLE",12,22);
            ButtonAt(root,"CREATE ROOM",0,-85,774,() => Connect?.Invoke(_quick,"create",""));
            var input = Tile(root,"Invite code",-141,-201,492,90,Mist,TableSkin.Style.Input);
            var bg = input.GetComponent<Image>();
            bg.raycastTarget = true;
            bg.color = new Color32(19,47,68,255);
            _code = input.gameObject.AddComponent<InputField>();
            _code.targetGraphic = bg;
            _code.textComponent = Label(input,"",0,32,408,80);
            _code.textComponent.supportRichText = false;
            var placeholder = Label(input,"8-CHARACTER CODE",0,23,408,80);
            placeholder.color = new Color32(171,202,220,255);
            _code.placeholder = placeholder;
            _code.characterLimit = 8;
            _code.onValidateInput = (s,i,c) => Uri.IsHexDigit(c) ? char.ToUpperInvariant(c) : '\0';
            var join = ButtonAt(root,"JOIN",258,-201,258,() => Connect?.Invoke(_quick,"join",_code.text));
            join.interactable = false;
            _code.onValueChanged.AddListener(s => join.interactable = s.Length == 8);
            ButtonAt(root,"ONLINE RANKINGS",0,-356,774,() => {
                leaderboard.transform.SetAsLastSibling();
                leaderboard.ShowOnline(_quick);
            });
            for (int i=0;i<4;i++)
                _seats[i] = Tile(_sheet,"Seat " + (i+1),155*(i-1.5f),42,112,112,Mist);
            _start = ButtonAt(_sheet,"START WITH BOTS",0,-185,730,() => Start?.Invoke(),true);
            ButtonAt(_sheet,"BACK TO MENU",0,-496,490,() => Cancel?.Invoke());
            Hide();
        }

        private void Mode()
        {
            Select(_fast,_quick);
            Select(_classic,!_quick);
            Reveal(_detail.transform,0,.94f);
            _detail.text = _quick ? "Seven tricks • One hand • 10s turns" : "First to 250 • 20s turns";
        }

        private static void Select(Button button, bool active)
        {
            button.GetComponent<TableSkin>().Configure(active ? TableSkin.Style.Primary : TableSkin.Style.Button,button);
            button.GetComponentInChildren<Text>().color = active ? Ink : Mist;
        }

        private void Open()
        {
            _overlay.transform.SetAsLastSibling();
            _overlay.SetActive(true);
            Reveal(_sheet);
            foreach (var seat in _seats) seat.gameObject.SetActive(false);
            _title.text = "PLAY ONLINE";
            _options.SetActive(true);
            _start.gameObject.SetActive(false);
            _code.text = "";
            Mode();
        }

        public void Hide()
        {
            _waiting = null;
            _overlay.SetActive(false);
        }

        public void Status(string text)
        {
            _waiting = null;
            _overlay.SetActive(true);
            _options.SetActive(false);
            _start.gameObject.SetActive(false);
            foreach (var seat in _seats) seat.gameObject.SetActive(false);
            _title.text = "ONLINE";
            _detail.text = text;
        }

        public void Waiting(OnlineSnapshot state)
        {
            Status("");
            _title.text = state.invite ? "ROOM   " + state.room : "FINDING PLAYERS";
            _start.gameObject.SetActive(state.invite && state.host == state.seat);
            int count = Array.FindAll(state.players,p => p.online).Length;
            for (int i=0;i<_seats.Length;i++)
            {
                var seat = _seats[i];
                seat.gameObject.SetActive(true);
                seat.GetComponent<Image>().color = i<count ? Mint : Mist;
                if (seat.childCount==0) Label(seat,"",0,21,106,76);
                var label = seat.GetComponentInChildren<Text>();
                label.text = i<count ? "IN" : "OPEN";
                label.color = i<count ? Mint : Mist;
                Reveal(seat,i*.06f);
            }
            _waiting = (state.quick ? "QUICK" : "CLASSIC") + $"   /   {count} of 4 players\nBots fill empty seats in ";
            _deadline = Time.unscaledTime + state.remaining / 1000f;
            _seconds = -1;
            Tick();
        }

        public void Tick()
        {
            if (_waiting == null) return;
            int left = Mathf.Max(0,Mathf.CeilToInt(_deadline - Time.unscaledTime));
            if (left == _seconds) return;
            _seconds = left;
            _detail.text = _waiting + left + "s";
        }

        private static RectTransform Rect(Transform parent,string name,float x,float y,float width,float height)
        {
            var r = (RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            r.SetParent(parent,false);
            r.anchoredPosition = new Vector2(x,y);
            r.sizeDelta = new Vector2(width,height);
            return r;
        }

        private Text Label(Transform parent,string text,float y,int size,float width=900,float height=120)
        {
            var label = Rect(parent,"Label",0,y,width,height).gameObject.AddComponent<Text>();
            label.font = _font;
            label.fontStyle = FontStyle.Bold;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color32(255,220,140,255);
            label.raycastTarget = false;
            label.text = text;
            return label;
        }

        private Button ButtonAt(Transform parent,string text,float x,float y,float width,Action click,bool primary=false)
        {
            var button = Object.Instantiate(_template,parent,false);
            button.name = text.Length == 0 ? "Mode" : text;
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(x,y);
            rect.sizeDelta = new Vector2(width,90);
            var caption = button.GetComponentInChildren<Text>();
            caption.text = text;
            caption.fontSize = 27;
            caption.color = primary ? Ink : Color.white;
            button.GetComponent<TableSkin>().Configure(primary ? TableSkin.Style.Primary : TableSkin.Style.Button,button);
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() => click());
            return button;
        }
    }
}

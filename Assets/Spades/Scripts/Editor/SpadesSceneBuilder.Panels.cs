using System.IO;
using Spades.Core;
using Spades.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Spades.Editor
{
    public sealed partial class SpadesSceneBuilder
    {
        private AvatarGraphic CreatePortrait(RectTransform parent, Vector2 pos, float size,
            bool grid = false, bool interactive = false)
        {
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Spades/Art/Profiles.png");
            if (!atlas) throw new System.InvalidOperationException("Missing profile atlas.");
            var half = Vector2.one * (size * .5f);
            var center = Vector2.one * .5f;
            var rect = CreateRect(grid ? "PortraitGrid" : "Portrait", parent, center, center, pos - half, pos + half);
            var graphic = rect.gameObject.AddComponent<AvatarGraphic>();
            graphic.raycastTarget = interactive;
            // Include the CHANGE caption in the portrait touch target.
            if (interactive) graphic.raycastPadding = new Vector4(-10, -32, -10, 0);
            var data = new SerializedObject(graphic);
            data.FindProperty("_atlas").objectReferenceValue = atlas;
            data.FindProperty("_grid").boolValue = grid;
            data.ApplyModifiedPropertiesWithoutUndo();
            return graphic;
        }

        private void ProfileLabel(RectTransform parent, string label, float y, int size, float x = 0, float width = 940)
        {
            var text = CreateText("ProfileLabel", parent, label, size, TextAnchor.MiddleCenter, FontStyle.Bold, GoldAccent);
            var center = Vector2.one * .5f;
            SetRect(text.rectTransform, center, center, new Vector2(x - width / 2, y - size),
                new Vector2(x + width / 2, y + size));
        }

        private SeatBadgeView CreateSeatBadge(RectTransform parent, int seatIndex, Vector2 centerPos)
        {
            var badge = CreatePanel($"SeatBadge_{seatIndex}", parent, PanelDark);
            SetRect(badge, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), centerPos - new Vector2(127f, 53f), centerPos + new Vector2(127f, 53f));

            var highlight = CreateImage("TurnHighlight", badge, _panelSprite, new Color(0.22f, 0.85f, 0.72f, 0.32f));
            highlight.type = Image.Type.Sliced;
            badge.gameObject.AddComponent<TableSkin>().Configure(TableSkin.Style.Seat, seat: seatIndex);
            highlight.gameObject.AddComponent<TableSkin>().Configure(TableSkin.Style.Turn);
            SetRect(highlight.rectTransform, Vector2.zero, Vector2.one, new Vector2(-5f, -5f), new Vector2(5f, 5f));
            highlight.transform.SetAsFirstSibling();
            highlight.gameObject.SetActive(false);

            var nameText = CreateText("Name", badge, SeatHelper.GetDefaultSeatName(seatIndex), 26, TextAnchor.MiddleCenter, FontStyle.Bold, TextLight);
            SetRect(nameText.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(100f, 0f), new Vector2(-12f, -4f));

            var bidText = CreateText("BidTricks", badge, "Bid: -", 24, TextAnchor.MiddleCenter, FontStyle.Normal, GoldAccent);
            SetRect(bidText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(100f, 4f), new Vector2(-12f, 0f));

            var bubble = CreatePanel("EmoteBubble", badge, TextLight);
            SetRect(bubble, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-60f, 6f), new Vector2(60f, 56f));
            var emoteText = CreateText("EmoteText", bubble, "Nice!", 22, TextAnchor.MiddleCenter, FontStyle.Bold, TextDark);
            SetRect(emoteText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bubble.gameObject.SetActive(false);

            var portrait = CreatePortrait(badge, new Vector2(-74, 0), 76);
            var comp = badge.gameObject.AddComponent<SeatBadgeView>();
            var so = new SerializedObject(comp);
            so.FindProperty("_nameText").objectReferenceValue = nameText;
            so.FindProperty("_avatar").objectReferenceValue = portrait;
            so.FindProperty("_bidTricksText").objectReferenceValue = bidText;
            so.FindProperty("_turnHighlight").objectReferenceValue = highlight;
            so.FindProperty("_emoteBubble").objectReferenceValue = bubble;
            so.FindProperty("_emoteText").objectReferenceValue = emoteText;
            so.ApplyModifiedPropertiesWithoutUndo();
            return comp;
        }

        private BidPickerView CreateBidPicker(RectTransform parent)
        {
            var backdrop = CreateBackdrop("BidPicker", parent);
            var panel = CreatePanel("Panel", backdrop, PanelElevated);
            SetRect(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-410f, -260f), new Vector2(410f, 260f));

            var hint = CreateText("Hint", panel, "How many tricks will you take?", 30, TextAnchor.MiddleCenter, FontStyle.Bold, GoldAccent);
            SetRect(hint.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -86f), new Vector2(-20f, -20f));

            var buttons = new Button[14];
            for (int i = 0; i < 14; i++)
            {
                int col = i % 5;
                int row = i / 5;
                float x = (row == 2 ? -225f : -300f) + col * 150f;
                float y = 78f - row * 116f;
                string label = i == 0 ? "NIL" : i.ToString();
                Color bg = i == 0 ? ButtonPrimary : ButtonSecondary;
                Color fg = i == 0 ? TextDark : TextLight;
                buttons[i] = CreateButton($"Bid_{i}", panel, label, bg, fg, 28);
                SetRect((RectTransform)buttons[i].transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x - 62f, y - 44f), new Vector2(x + 62f, y + 44f));
            }

            var comp = backdrop.gameObject.AddComponent<BidPickerView>();
            var so = new SerializedObject(comp);
            so.FindProperty("_panel").objectReferenceValue = panel;
            so.FindProperty("_hintText").objectReferenceValue = hint;
            SetObjectArray(so.FindProperty("_bidButtons"), buttons);
            so.ApplyModifiedPropertiesWithoutUndo();
            backdrop.gameObject.SetActive(false);
            return comp;
        }

        private void CreateLeaveDialog(RectTransform parent, SerializedObject controller)
        {
            var backdrop = CreateBackdrop("LeaveMatch", parent);
            var panel = CreatePanel("Panel", backdrop, PanelElevated);
            var center = new Vector2(.5f, .5f);
            SetRect(panel, center, center, new Vector2(-420,-215), new Vector2(420,215));

            var title = CreateText("Title", panel, "LEAVE MATCH?", 44, TextAnchor.MiddleCenter, FontStyle.Bold, GoldAccent);
            SetRect(title.rectTransform, center, center, new Vector2(-330,94), new Vector2(330,178));
            var message = CreateText("Message", panel, "", 30, TextAnchor.MiddleCenter, FontStyle.Normal, TextLight);
            SetRect(message.rectTransform, center, center, new Vector2(-380,-24), new Vector2(380,86));

            var leave = CreateButton("LeaveButton", panel, "LEAVE", ButtonSecondary, TextLight, 32);
            SetRect((RectTransform)leave.transform, center, center, new Vector2(-366,-157), new Vector2(-16,-57));
            var stay = CreateButton("StayButton", panel, "KEEP PLAYING", ButtonPrimary, TextDark, 32);
            SetRect((RectTransform)stay.transform, center, center, new Vector2(16,-157), new Vector2(366,-57));

            controller.FindProperty("_leaveDialog").objectReferenceValue = backdrop.gameObject;
            controller.FindProperty("_leaveMessage").objectReferenceValue = message;
            controller.FindProperty("_stayButton").objectReferenceValue = stay;
            controller.FindProperty("_leaveButton").objectReferenceValue = leave;
            backdrop.gameObject.SetActive(false);
        }

        private ScoreboardView CreateScoreboard(RectTransform parent)
        {
            var backdrop = CreateBackdrop("Scoreboard", parent);
            var panel = CreatePanel("Panel", backdrop, PanelElevated);
            var center = new Vector2(.5f, .5f);
            SetRect(panel, center, center, new Vector2(-464,-590), new Vector2(464,590));
            var comp = backdrop.gameObject.AddComponent<ScoreboardView>();
            var so = new SerializedObject(comp);
            void Bind(string key, Object value) => so.FindProperty(key).objectReferenceValue = value;
            Bind("_panel", panel);

            void Place(RectTransform rect, float x, float y, float w, float h)
            {
                var pos = new Vector2(x, -y);
                var half = new Vector2(w,h) * .5f;
                SetRect(rect, Vector2.up, Vector2.up, pos-half, pos+half);
            }

            Text Label(RectTransform root, string name, string value, int size, Color color,
                float x, float y, float width, float height = 56)
            {
                var label = CreateText(name, root, value, size, TextAnchor.MiddleCenter, FontStyle.Bold, color);
                Place(label.rectTransform, x,y,width,height);
                return label;
            }

            Button ActionButton(RectTransform root, string name, string caption, float x, float y,
                float width, bool primary = false)
            {
                var button = CreateButton(name, root, caption, primary ? ButtonPrimary : ButtonSecondary,
                    primary ? TextDark : TextLight, 34);
                Place((RectTransform)button.transform, x,y,width,96);
                return button;
            }

            Bind("_title", Label(panel,"Title","MATCH SCORE",34,GoldAccent,464,64,700));
            Bind("_lead", Label(panel,"Lead","",48,TextLight,464,135,840,76));
            var details = CreateRect("Hand details", panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Bind("_details", details);
            Bind("_previous", ActionButton(details,"Previous","<",132,558,128));
            Bind("_next", ActionButton(details,"Next",">",796,558,128));
            Bind("_hand", Label(details,"Selected hand","",34,GoldAccent,464,558,480));
            string[] rows = { "Tricks / bid", "Contract", "Nil", "Bag penalty", "Hand total" };
            for (int i = 0; i < rows.Length; i++)
            {
                int y = 661 + i * 72;
                var line = CreateImage("Rule", details, null, i == 4 ?
                    new Color(1,.8f,.4f,.55f) : new Color(.6f,.83f,1,.15f));
                line.raycastTarget = false;
                Place(line.rectTransform,464,y-36,800,2);
                Label(details,rows[i],rows[i],i == 4 ? 32 : 28,i == 4 ? GoldAccent : TextMuted,464,y,290);
            }

            void Team(string key, string name, int x, Color tint)
            {
                var card = CreatePanel(name, panel, tint);
                card.gameObject.AddComponent<TableSkin>().Configure(TableSkin.Style.Tile);
                Place(card,x,335,400,284);
                Label(card,"Team",name,30,tint,200,42,380);
                Bind(key+".total", Label(card,"Score","",84,TextLight,200,122,380,114));
                Bind(key+".bags", Label(card,"Bags","",24,tint,200,205,380));
                var pips = so.FindProperty(key+".pips");
                pips.arraySize = 10;
                for (int i = 0; i < 10; i++)
                {
                    var pip = CreateImage("Bag",card,null,tint);
                    pip.raycastTarget = false;
                    Place(pip.rectTransform,56+i*32,246,25,12);
                    pips.GetArrayElementAtIndex(i).objectReferenceValue = pip;
                }
                string[] fields = { "tricks", "contract", "nil", "penalty", "net" };
                for (int i = 0; i < fields.Length; i++)
                    Bind(key+"."+fields[i], Label(details,name+" "+fields[i],"",i == 4 ? 44 : 32,
                        i == 0 ? tint : TextLight,x,661+i*72,190,64));
            }

            Team("_us","US",250,new Color32(101,247,210,255));
            Team("_them","THEM",678,new Color32(255,147,138,255));
            Bind("_rules", Label(panel,"Rules","",32,TextMuted,464,748,810,450));
            Bind("_closeButton", ActionButton(panel,"CloseButton","CLOSE",464,1070,480));
            Bind("_nextHandButton", ActionButton(panel,"NextHandButton","NEXT HAND",464,1070,640,true));
            so.ApplyModifiedPropertiesWithoutUndo();
            backdrop.gameObject.SetActive(false);
            return comp;
        }

        private ResultView CreateResultView(RectTransform parent)
        {
            var backdrop = CreateBackdrop("ResultView", parent);
            var panel = CreatePanel("Panel", backdrop, PanelElevated);
            SetRect(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-410f, -350f), new Vector2(410f, 350f));

            var title = CreateText("Title", panel, "VICTORY!", 56, TextAnchor.MiddleCenter, FontStyle.Bold, GoldAccent);
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -120f), new Vector2(-20f, -30f));

            var scoreText = CreateText("Scores", panel, "", 30, TextAnchor.MiddleCenter, FontStyle.Normal, TextLight);
            SetRect(scoreText.rectTransform, new Vector2(0.06f, 0.44f), new Vector2(0.94f, 0.78f), Vector2.zero, Vector2.zero);

            var statusText = CreateText("UploadStatus", panel, "", 22, TextAnchor.MiddleCenter, FontStyle.Normal, TextMuted);
            SetRect(statusText.rectTransform, new Vector2(0.06f, 0.30f), new Vector2(0.94f, 0.42f), Vector2.zero, Vector2.zero);

            var retryBtn = CreateButton("RetryUploadButton", panel, "RETRY UPLOAD", ButtonSecondary, GoldAccent, 22);
            SetRect((RectTransform)retryBtn.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-170f, 136f), new Vector2(170f, 196f));
            retryBtn.gameObject.SetActive(false);

            var playAgainBtn = CreateButton("PlayAgainButton", panel, "PLAY AGAIN", ButtonPrimary, TextDark, 28);
            SetRect((RectTransform)playAgainBtn.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-300f, 36f), new Vector2(-16f, 114f));

            var menuBtn = CreateButton("MenuButton", panel, "MENU", ButtonSecondary, TextLight, 28);
            SetRect((RectTransform)menuBtn.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(16f, 36f), new Vector2(300f, 114f));

            var comp = backdrop.gameObject.AddComponent<ResultView>();
            var so = new SerializedObject(comp);
            so.FindProperty("_panel").objectReferenceValue = panel;
            so.FindProperty("_titleText").objectReferenceValue = title;
            so.FindProperty("_scoreText").objectReferenceValue = scoreText;
            so.FindProperty("_statusText").objectReferenceValue = statusText;
            so.FindProperty("_playAgainButton").objectReferenceValue = playAgainBtn;
            so.FindProperty("_menuButton").objectReferenceValue = menuBtn;
            so.FindProperty("_retryUploadButton").objectReferenceValue = retryBtn;
            so.ApplyModifiedPropertiesWithoutUndo();
            backdrop.gameObject.SetActive(false);
            return comp;
        }

        private LeaderboardView CreateLeaderboard(RectTransform parent, SpadesApiClient apiClient)
        {
            var backdrop = CreateBackdrop("LeaderboardView", parent);
            var panel = CreatePanel("Panel", backdrop, PanelElevated);
            SetRect(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-420f, -420f), new Vector2(420f, 420f));

            var title = CreateText("Title", panel, "LEADERBOARD", 36, TextAnchor.MiddleCenter, FontStyle.Bold, GoldAccent);
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -88f), new Vector2(-20f, -24f));

            var status = CreateText("Status", panel, "", 22, TextAnchor.MiddleCenter, FontStyle.Normal, TextMuted);
            SetRect(status.rectTransform, new Vector2(0.06f, 0.80f), new Vector2(0.94f, 0.87f), Vector2.zero, Vector2.zero);

            var body = CreateText("Body", panel, "", 24, TextAnchor.UpperLeft, FontStyle.Normal, TextLight);
            SetRect(body.rectTransform, new Vector2(0.08f, 0.19f), new Vector2(0.92f, 0.78f), Vector2.zero, Vector2.zero);

            var retryBtn = CreateButton("RetryButton", panel, "RETRY", ButtonPrimary, TextDark, 24);
            SetRect((RectTransform)retryBtn.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-260f, 36f), new Vector2(-16f, 110f));

            var closeBtn = CreateButton("CloseButton", panel, "CLOSE", ButtonSecondary, TextLight, 26);
            SetRect((RectTransform)closeBtn.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(16f, 36f), new Vector2(260f, 110f));

            var comp = backdrop.gameObject.AddComponent<LeaderboardView>();
            var so = new SerializedObject(comp);
            so.FindProperty("_panel").objectReferenceValue = panel;
            so.FindProperty("_bodyText").objectReferenceValue = body;
            so.FindProperty("_statusText").objectReferenceValue = status;
            so.FindProperty("_retryButton").objectReferenceValue = retryBtn;
            so.FindProperty("_closeButton").objectReferenceValue = closeBtn;
            so.FindProperty("_apiClient").objectReferenceValue = apiClient;
            so.ApplyModifiedPropertiesWithoutUndo();
            backdrop.gameObject.SetActive(false);
            return comp;
        }

    }
}

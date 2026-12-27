using UnityEngine;
using UnityEngine.UIElements;
using static Spades.Runtime.MatchUI;

namespace Spades.Runtime
{
    internal sealed class ProfilePicker
    {
        private const string Preference = "Spades.Profile";
        private readonly int[] _pool = new int[36];
        public int Selected { get; private set; }

        public ProfilePicker(VisualElement home,VisualElement panel,SpadesAudio audio,TableEffects effects)
        {
            var avatar = home.Find("avatar");
            Selected = Mathf.Clamp(PlayerPrefs.GetInt(Preference),0,35);
            avatar.Portrait(Selected);
            home.Click("profile",()=>
            {
                effects.Clear();
                audio.Play(SpadesSfx.UiTap);
                panel.Find("face"+Selected).AddToClassList("selected");
                panel.Open();
            });
            panel.Click("back",()=>panel.Visible(false));
            for(int i=0;i<36;i++)
            {
                int index = i;
                panel.Click("face"+i,()=>
                {
                    panel.Find("face"+Selected).RemoveFromClassList("selected");
                    Selected = index;
                    PlayerPrefs.SetInt(Preference,index);
                    PlayerPrefs.Save();
                    avatar.Portrait(index);
                    panel.Visible(false);
                    audio.Play(SpadesSfx.UiTap);
                    Reveal(avatar);
                });
            }
        }
        public void AssignSeats(SeatBadgeView[] seats)
        {
            seats[0].ShowAvatar(Selected);
            // Sample without replacement, excluding the human's portrait.
            int remaining = 0;
            for (int i = 0; i < _pool.Length; i++)
                if (i != Selected) _pool[remaining++] = i;
            for (int i = 1; i < seats.Length; i++)
            {
                int pick = Random.Range(0, remaining);
                seats[i].ShowAvatar(_pool[pick]);
                _pool[pick] = _pool[--remaining];
            }
        }
    }
}

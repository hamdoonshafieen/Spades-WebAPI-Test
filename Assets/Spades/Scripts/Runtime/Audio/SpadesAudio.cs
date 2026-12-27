using System;
using UnityEngine;

namespace Spades.Runtime
{
    public enum SpadesSfx : byte
    {
        CardDeal = 0,
        CardPlay = 1,
        TrickWin = 2,
        BidSelect = 3,
        UiTap = 4,
        SpadesBroken = 5,
        MatchWin = 6,
        MatchLose = 7,
        IllegalTap = 8,
        CardCollect = 9
    }

    /// <summary>
    /// Audio service with explicit Inspector-assigned AudioClips and persisted mute setting.
    /// </summary>
    public sealed class SpadesAudio : MonoBehaviour
    {
        private const string MutePrefKey = "spades_sfx_muted";

        [SerializeField] private AudioSource _source;
        [SerializeField] private AudioClip _cardDeal;
        [SerializeField] private AudioClip _cardPlay;
        [SerializeField] private AudioClip _cardPlayLight;
        [SerializeField] private AudioClip _cardPlayLow;
        [SerializeField] private AudioClip _cardCollect;
        [SerializeField] private AudioClip _trickWin;
        [SerializeField] private AudioClip _bidSelect;
        [SerializeField] private AudioClip _uiTap;
        [SerializeField] private AudioClip _spadesBroken;
        [SerializeField] private AudioClip _matchWin;
        [SerializeField] private AudioClip _matchLose;
        [SerializeField] private AudioClip _illegalTap;

        private int _landingIndex;

        public bool IsMuted { get; private set; }

        public event Action<bool> OnMuteChanged;

        private void Awake()
        {
            if (_source == null)
                throw new InvalidOperationException($"{nameof(SpadesAudio)} requires an assigned AudioSource.");

            IsMuted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;
            _source.mute = IsMuted;
        }

        public void SetMuted(bool muted)
        {
            IsMuted = muted;
            if (muted) _source.Stop();
            _source.mute = muted;
            PlayerPrefs.SetInt(MutePrefKey, muted ? 1 : 0);
            PlayerPrefs.Save();
            OnMuteChanged?.Invoke(muted);
        }

        public void PlayUnlock(AudioClip clip)
        {
            if (!IsMuted) _source.PlayOneShot(clip);
        }

        public void StopAll() => _source.Stop();

        public void ToggleMute() => SetMuted(!IsMuted);

        public void Play(SpadesSfx sfx, float volume = 1f)
        {
            if (IsMuted) return;

            AudioClip clip = sfx switch
            {
                SpadesSfx.CardDeal => _cardDeal,
                SpadesSfx.CardPlay => (_landingIndex++ % 3) switch
                {
                    0 => _cardPlay,
                    1 => _cardPlayLight,
                    _ => _cardPlayLow
                },
                SpadesSfx.CardCollect => _cardCollect,
                SpadesSfx.TrickWin => _trickWin,
                SpadesSfx.BidSelect => _bidSelect,
                SpadesSfx.UiTap => _uiTap,
                SpadesSfx.SpadesBroken => _spadesBroken,
                SpadesSfx.MatchWin => _matchWin,
                SpadesSfx.MatchLose => _matchLose,
                SpadesSfx.IllegalTap => _illegalTap,
                _ => null
            };

            if (clip == null)
                throw new InvalidOperationException($"{nameof(SpadesAudio)} is missing AudioClip for {sfx}.");

            _source.PlayOneShot(clip, volume);
        }
    }
}

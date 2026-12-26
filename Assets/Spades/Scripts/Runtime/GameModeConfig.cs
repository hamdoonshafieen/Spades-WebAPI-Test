using System;
using Spades.Core;
using UnityEngine;

namespace Spades.Runtime
{
    [CreateAssetMenu(menuName = "Spades/Game Mode")]
    public sealed class GameModeConfig : ScriptableObject
    {
        [SerializeField] private bool _quick;
        [SerializeField, Range(5, 60)] private int _turnSeconds = 20;
        [SerializeField, Min(1)] private int _classicTarget = 250;

        public int ClassicTarget => _classicTarget;
        public bool Quick => _quick;
        public int TurnSeconds => _turnSeconds;

        public MatchConfig CreateMatch(int seed)
        {
            if (_turnSeconds < 5 || _turnSeconds > 60 || _classicTarget < 1)
                throw new InvalidOperationException($"Invalid settings for {name}.");
            return new MatchConfig { InitialSeed = seed, Quick = _quick, WinningScore = _classicTarget };
        }
    }
}

using System;

namespace Spades.Core
{
    public enum SnapshotChange { Stale, Lobby, NewMatch, RestoreTable, Move, Refresh }

    // The server projects only the authenticated seat's hand. Rotate seats and teams
    // once at this boundary so both sets of presenters always put the player south.
#pragma warning disable CS0649
    [Serializable]
    public sealed class OnlineSnapshot
    {
        [Serializable] public class Player { public string name; public int avatar; public bool online, bot; }
        [Serializable] public class Play { public int seat, card; }
        [Serializable] public class Hand { public Team[] teams; }
        [Serializable] public class Team
        {
            public int bid, tricks, contract, nil, extras, penalty, bags, net;
            public TeamHandScoreBreakdown Summary(int index) => new TeamHandScoreBreakdown
            {
                TeamIndex = index, ContractBid = bid, ContractTricks = tricks,
                ContractPoints = contract, NilPoints = nil, BagsEarned = extras,
                BagPenaltyPoints = penalty, BagPenaltyCount = penalty / 100,
                MadeContract = tricks >= bid, NetPoints = net, NewBags = bags
            };
        }

        public string type, room, phase, match;
        public bool quick, invite, broken, saved, voted;
        public int seat, host, version, remaining, turn, handNumber, trickNumber, winner, value;
        public int[] hand, bids, tricks, scores, bags;
        public Player[] players;
        public Play[] trick;
        public Hand[] history;
        public int Local(int absolute) => (absolute - seat + 4) % 4;
        public int Winner => winner < 0 ? winner : winner ^ (seat & 1);

        // A version advances on a move, not on a presence change or a rematch vote.
        // Only adjacent versions within the same hand can be animated as one move.
        public SnapshotChange ChangeFrom(OnlineSnapshot previous, bool reconnecting)
        {
            if (previous != null && room == previous.room && version < previous.version)
                return SnapshotChange.Stale;
            if (phase == "lobby") return SnapshotChange.Lobby;
            if (previous == null || room != previous.room || match != previous.match)
                return SnapshotChange.NewMatch;
            if (reconnecting || handNumber != previous.handNumber || version > previous.version + 1)
                return SnapshotChange.RestoreTable;
            return version == previous.version ? SnapshotChange.Refresh : SnapshotChange.Move;
        }

        public void Project(SpadesGameState s)
        {
            s.Phase = phase switch
            {
                "bid" => GamePhase.Bidding, "play" => GamePhase.Playing,
                "collect" => GamePhase.TrickComplete, "between" => GamePhase.HandComplete,
                "done" => GamePhase.MatchComplete, _ => throw new InvalidOperationException(phase)
            };
            s.CurrentTurnSeat = Local(turn);
            s.HandNumber = handNumber;
            s.TrickNumber = trickNumber;
            s.SpadesBroken = broken;
            s.WinningTeam = Winner;
            s.CurrentTrick.Clear();
            foreach (var p in trick) s.CurrentTrick.Add(new PlayedCard(Local(p.seat), Card.FromIndex(p.card)));
            for (int i = 0; i < 4; i++)
            {
                s.Hands[i].Clear();
                s.Bids[Local(i)] = bids[i];
                s.TricksWon[Local(i)] = tricks[i];
            }
            foreach (int id in hand) s.Hands[0].Add(Card.FromIndex(id));
            int us = seat & 1;
            for (int i = 0; i < 2; i++) s.TeamScores[i] = new TeamScore(scores[i ^ us], bags[i ^ us]);
            while (s.HandHistory.Count < history.Length)
            {
                int n = s.HandHistory.Count;
                var teams = history[n].teams;
                s.HandHistory.Add(new HandResult {
                    HandNumber = n + 1, Team0 = teams[us].Summary(0), Team1 = teams[1-us].Summary(1),
                    WinningTeam = n + 1 == handNumber ? Winner : -1
                });
            }
        }
    }
#pragma warning restore CS0649
}

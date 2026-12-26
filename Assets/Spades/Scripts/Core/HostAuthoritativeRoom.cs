using System;

namespace Spades.Core
{
    public enum SeatControlType : byte
    {
        Bot = 0,
        Human = 1,
        HumanDisconnectedBotTakeover = 2
    }

    [Serializable]
    public struct SeatInfo
    {
        public int Seat;
        public string PlayerId;
        public string DisplayName;
        public SeatControlType ControlType;
    }

    /// <summary>
    /// Host-authoritative private room model supporting:
    /// - 6-character alphanumeric room codes
    /// - 2+ humans with bots filling empty seats
    /// - Server/host validation of every bid and card play
    /// - Per-player private hand projection (no hidden cards leaked)
    /// - Marks disconnected seats for bot control and restores ownership on rejoin.
    /// Transport and authenticated player identity are outside this model.
    /// </summary>
    public sealed class HostAuthoritativeRoom
    {
        private const string RoomCodeChars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        public string RoomCode { get; }
        public SpadesGameEngine Engine { get; } = new SpadesGameEngine();
        public SeatInfo[] Seats { get; } = new SeatInfo[SpadesConstants.PlayerCount];

        public HostAuthoritativeRoom(string roomCode = null, int? seed = null)
        {
            RoomCode = string.IsNullOrWhiteSpace(roomCode)
                ? GenerateRoomCode(seed ?? Environment.TickCount)
                : roomCode.Trim().ToUpperInvariant();

            for (int i = 0; i < SpadesConstants.PlayerCount; i++)
            {
                Seats[i] = new SeatInfo
                {
                    Seat = i,
                    PlayerId = string.Empty,
                    DisplayName = SeatHelper.GetDefaultSeatName(i),
                    ControlType = SeatControlType.Bot
                };
            }
        }

        public static string GenerateRoomCode(int seed)
        {
            var rng = new SeededRng(seed);
            Span<char> chars = stackalloc char[6];
            for (int i = 0; i < chars.Length; i++)
            {
                chars[i] = RoomCodeChars[rng.NextInt(RoomCodeChars.Length)];
            }
            return new string(chars);
        }

        public bool TryJoinPlayer(string playerId, string displayName, out int assignedSeat)
        {
            assignedSeat = -1;
            if (string.IsNullOrWhiteSpace(playerId))
                return false;

            // Check if rejoining an existing disconnected or active seat.
            for (int i = 0; i < SpadesConstants.PlayerCount; i++)
            {
                if (Seats[i].PlayerId == playerId)
                {
                    Seats[i].ControlType = SeatControlType.Human;
                    if (!string.IsNullOrWhiteSpace(displayName))
                        Seats[i].DisplayName = displayName.Trim();
                    assignedSeat = i;
                    return true;
                }
            }

            // Otherwise assign the first available bot seat.
            for (int i = 0; i < SpadesConstants.PlayerCount; i++)
            {
                if (Seats[i].ControlType == SeatControlType.Bot && string.IsNullOrEmpty(Seats[i].PlayerId))
                {
                    Seats[i].PlayerId = playerId;
                    Seats[i].DisplayName = string.IsNullOrWhiteSpace(displayName)
                        ? SeatHelper.GetDefaultSeatName(i)
                        : displayName.Trim();
                    Seats[i].ControlType = SeatControlType.Human;
                    assignedSeat = i;
                    return true;
                }
            }

            return false;
        }

        public bool MarkDisconnected(string playerId)
        {
            for (int i = 0; i < SpadesConstants.PlayerCount; i++)
            {
                if (Seats[i].ControlType == SeatControlType.Human && Seats[i].PlayerId == playerId)
                {
                    Seats[i].ControlType = SeatControlType.HumanDisconnectedBotTakeover;
                    return true;
                }
            }
            return false;
        }

        public bool RejoinPlayer(string playerId, out int seat)
        {
            seat = -1;
            for (int i = 0; i < SpadesConstants.PlayerCount; i++)
            {
                if (Seats[i].PlayerId == playerId && Seats[i].ControlType == SeatControlType.HumanDisconnectedBotTakeover)
                {
                    Seats[i].ControlType = SeatControlType.Human;
                    seat = i;
                    return true;
                }
            }
            return false;
        }

        public int HumanCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < SpadesConstants.PlayerCount; i++)
                {
                    if (Seats[i].ControlType == SeatControlType.Human)
                        count++;
                }
                return count;
            }
        }

        public bool IsBotControlled(int seat)
        {
            if (!SeatHelper.IsValidSeat(seat))
                throw new ArgumentOutOfRangeException(nameof(seat), seat, "Invalid seat.");
            return Seats[seat].ControlType != SeatControlType.Human;
        }

        public MoveResult SubmitBid(string playerId, int seat, int bid)
        {
            if (!IsAuthorizedForSeat(playerId, seat))
                return MoveResult.Fail(MoveError.InvalidSeat, "Player is not authorized for this seat.");
            return Engine.PlaceBid(seat, bid);
        }

        public MoveResult SubmitPlay(string playerId, int seat, Card card, bool autoResolveTrick = true)
        {
            if (!IsAuthorizedForSeat(playerId, seat))
                return MoveResult.Fail(MoveError.InvalidSeat, "Player is not authorized for this seat.");
            return Engine.PlayCard(seat, card, autoResolveTrick);
        }

        public void GetPrivateView(string playerId, int seat, PlayerView destination)
        {
            if (!IsAuthorizedForSeat(playerId, seat))
                throw new UnauthorizedAccessException($"Player '{playerId}' cannot view seat {seat}'s hand.");
            Engine.State.FillPlayerView(seat, destination);
        }

        private bool IsAuthorizedForSeat(string playerId, int seat)
        {
            if (!SeatHelper.IsValidSeat(seat)) return false;
            return Seats[seat].ControlType == SeatControlType.Human && Seats[seat].PlayerId == playerId;
        }
    }
}

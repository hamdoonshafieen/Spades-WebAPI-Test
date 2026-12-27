# Multiplayer | Four seats, four private views

The same table supports public matchmaking and private rooms. Each guest sees their hand at the bottom and their partner opposite. The server owns the deal, clock, legal moves and score.

## Joining a table

While you wait, each connected player’s selected portrait appears in their seat. Your seat is marked **YOU** in gold. Other players show their nicknames, and vacant seats show **OPEN**.

| Entry | How the game starts |
|---|---|
| **Find Match** | [MatchQueue](../worker/src/online.js) groups guests by mode. Four seats start immediately. Bots fill vacancies after 15 seconds. |
| **Create Private Room** | The host shares an eight-character code. A full room starts immediately. The host can start early with bots or wait for the 90-second deadline. |
| **Play Again** | Connected guests vote for a rematch after the result. |

## Following one move

1. [OnlineSession](../Assets/Spades/Scripts/Runtime/Networking/OnlineSession.cs) sends the chosen move with the current state version.
2. [GameRoom](../worker/src/gameRoom.js) identifies the seat from the WebSocket attachment. The [room logic](../worker/src/room.js) rejects stale commands and applies the [game rules](../worker/src/game.js).
3. The room persists the state and its next deadline. Each socket receives public table information and only that guest’s hand. The server clock keeps running while **Scores** or the **Menu** confirmation is open. Between Classic hands, the room schedules the next deal after 6.5 seconds. Closing the recap does not advance the deal.
4. [OnlineSnapshot](../Assets/Spades/Scripts/Core/OnlineSnapshot.cs) rotates seats and teams into the local perspective. Unity renders the result with the same card pool and HUD used for solo play.

## Reconnection and results

The [snapshot tests](../Assets/Spades/Tests/EditMode/OnlineSnapshotTests.cs) use a player at version 7. Version 8 can animate as a single move within the same hand. Version 10 requires restoring the hand and current trick because the client missed intermediate moves. Another version 7 can update presence or rematch votes without playing a card again. During reconnect, even version 7 restores the table. Older versions from the same room are ignored.

[OnlineConnection](../Assets/Spades/Scripts/Runtime/Networking/OnlineConnection.cs) chooses the retry path based on whether the client has received a room snapshot.

| Connection stage | Client behavior |
|---|---|
| Before the first snapshot | Allow 10 seconds per WebSocket handshake. After a transient failure, retry up to three times with delays of 1, 2 and 3 seconds. |
| Open socket | Start the heartbeat timer before exposing the socket to the Unity update loop. Send a ping every 6 seconds. Abort after 18 seconds without a first snapshot or, once ready, without a message. Pongs alone cannot keep the initial wait alive. |
| Interrupted session | Resume the same room with the guest key. Retry up to five times with delays of 1 through 5 seconds. A state snapshot resets the failure count. |

For intermittent failures, check the Unity Console or Android logcat for the failed stage (handshake, first snapshot or receive), attempt number and exception type. Timeout warnings distinguish a missing first snapshot from a stalled heartbeat.

A session key identifies the returning guest. The invite code alone cannot reclaim an occupied seat. Bots cover disconnected players. If everyone disconnects during play, the room waits 60 seconds. Choosing **Keep Playing** preserves the session. Confirming **Leave** or restarting the app discards the guest key.

The room writes one result per human seat and match. Quick and Classic have separate online rankings. A failed write can be retried during the result window without counting a seat twice. Guest names identify leaderboard rows, so identical nicknames share a ranking.

The [WebSocket integration scenario](../worker/integration/sockets.js) runs four clients through private deals, an out-of-turn bid, reconnection, completion and rematch voting. It also exercises a private room with bots.

[Backend setup](../worker/README.md) · [Back to the project](../README.md)

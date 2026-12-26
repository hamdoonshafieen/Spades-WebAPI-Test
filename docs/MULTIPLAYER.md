# Multiplayer | Four seats, four private views

The same table supports public matchmaking and private rooms. Each guest sees their hand at the bottom and their partner opposite. The server owns the deal, clock, legal moves and score.

## Joining a table

| Entry | How the game starts |
|---|---|
| **Find Match** | [MatchQueue](../worker/src/online.js) groups guests by mode. Four seats start immediately. Bots fill vacancies after 15 seconds. |
| **Create Private Room** | The host shares an eight-character code. A full room starts immediately. The host can start early with bots or wait for the 90-second deadline. |
| **Play Again** | Connected guests vote for a rematch after the result. |

## Following one move

1. [OnlineSession](../Assets/Spades/Scripts/Runtime/Networking/OnlineSession.cs) sends the chosen move with the current state version.
2. [GameRoom](../worker/src/gameRoom.js) identifies the seat from the WebSocket attachment. The [room logic](../worker/src/room.js) rejects stale commands and applies the [game rules](../worker/src/game.js).
3. The room persists the state and its next deadline. Each socket receives public table information and only that guest’s hand. Opening the score overlay leaves the online clock running.
4. [OnlineSnapshot](../Assets/Spades/Scripts/Core/OnlineSnapshot.cs) rotates seats and teams into the local perspective. Unity renders the result with the same card pool and HUD used for solo play.

## Reconnection and results

[OnlineConnection](../Assets/Spades/Scripts/Runtime/Networking/OnlineConnection.cs) uses heartbeats and up to five reconnect attempts. A session key identifies the returning guest. The invite code alone cannot reclaim an occupied seat. Bots cover disconnected players. If everyone disconnects during play, the room waits 60 seconds. Returning to the menu or restarting the app discards the guest key.

The room writes one result per human seat and match. Quick and Classic have separate online rankings. A failed write can be retried during the result window without counting a seat twice. Guest names identify leaderboard rows, so identical nicknames share a ranking.

The [WebSocket integration scenario](../worker/integration/sockets.js) runs four clients through private deals, an out-of-turn bid, reconnection, completion and rematch voting. It also exercises a private room with bots.

[Backend setup](../worker/README.md) · [Back to the project](../README.md)

# From a tap to a score

1. The controller reads a GameModeConfig asset once per match. MatchConfig selects Classic or Quick in plain C#. The deck uses the original shuffle and filters out low ranks in Quick, preserving sprite IDs. Replay requires the mode configuration alongside recorded seeds and moves.
2. Bots receive a reused PlayerView with their own hand and public information. Human taps, bots and timeouts pass through the same legality checks. A player must follow suit and may lead spades only after spades break or when holding only spades.
3. On the fourth card the engine waits in TrickComplete. CardTablePresenter gathers the trick and returns views to the pool. TurnController then resolves it. The winner leads. At the hand boundary the engine scores the two teams.
4. A made contract earns ten times the bid plus one per extra trick. Missing costs ten times the bid. Classic Nil earns 100 for no tricks or loses 100 otherwise. Nil tricks do not help the partner. Ten bags cost 100. Quick ends after one hand. WinningTeam uses −1 for continuing play and −2 for a draw.
5. The result panel opens before networking. MatchSubmissionService retries the same match ID and ignores stale callbacks. Only standard Classic submits. PlaytestMetrics sends separate optional snapshots. Neither service gates the next turn.

## Configuration

The [mode assets](../Assets/Spades/Configs) define decision timers and the Classic target. Custom targets are unranked. The [panel builder](../Assets/Spades/Scripts/Editor/SpadesSceneBuilder.Panels.cs) generates the scene UI. The [EditMode suite](../Assets/Spades/Tests/EditMode) exercises rule changes independently of that scene.

## Runtime ownership

SpadesGameController keeps the serialized references used by the saved scene and scene builder. It owns match boundaries and engine subscriptions. Five collaborators handle the main local flow.

| Class | Responsibility |
| --- | --- |
| [MainMenuPresenter](../Assets/Spades/Scripts/Runtime/UI/MainMenuPresenter.cs) | Name validation, profile setup, mode selection and crest animation |
| [TurnController](../Assets/Spades/Scripts/Runtime/TurnController.cs) | One active coroutine, player input, timeout moves, bot decisions and trick resolution |
| [CardTablePresenter](../Assets/Spades/Scripts/Runtime/Cards/CardTablePresenter.cs) | Hand layout, legal card highlighting, pooled views and animation timing |
| [TableHudPresenter](../Assets/Spades/Scripts/Runtime/UI/TableHudPresenter.cs) | Score tracks, seat highlights, bids, emotes and winner feedback |
| [MatchResultPresenter](../Assets/Spades/Scripts/Runtime/UI/MatchResultPresenter.cs) | Result display, rematch callbacks and ranked submission eligibility |

Returning to the menu stops the turn coroutine before releasing the cards. Trick resolution can synchronously open the results panel, so the turn controller clears its coroutine handle before calling the engine.

## Network sessions

Local play uses TurnController. [Online play](MULTIPLAYER.md) uses OnlineSession and a server-owned game clock. Both share the scene presenters. The client projects authoritative snapshots into the existing display state without running local bots, submitting local scores or resolving online tricks. The original C# HostAuthoritativeRoom remains a separate rules prototype.

## Leaderboards

[LeaderboardView](../Assets/Spades/Scripts/Runtime/UI/LeaderboardView.cs) owns loading, retry and request lifetime. Closing the modal invalidates outstanding callbacks. [LeaderboardTable](../Assets/Spades/Scripts/Runtime/UI/LeaderboardTable.cs) owns the ten reusable rows, rank styling and portrait selection.

[Back to the project](../README.md)

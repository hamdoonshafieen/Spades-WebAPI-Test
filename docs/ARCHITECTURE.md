# From a tap to a score

1. The controller reads a GameModeConfig asset once per match. MatchConfig selects Classic or Quick in plain C#. The deck uses the original shuffle and filters out low ranks in Quick, preserving sprite IDs. Replay requires the mode configuration alongside recorded seeds and moves.
2. Bots receive a reused PlayerView with their own hand and public information. Human taps, bots and timeouts pass through the same legality checks. A player must follow suit and may lead spades only after spades break or when holding only spades.
3. On the fourth card the engine waits in TrickComplete. CardTablePresenter gathers the trick and returns views to the pool. TurnController then resolves it. The winner leads. At the hand boundary the engine scores the two teams.
4. A made contract earns ten times the bid plus one per extra trick. Missing costs ten times the bid. Classic Nil earns 100 for no tricks or loses 100 otherwise. Nil tricks do not help the partner. Ten bags cost 100. Quick ends after one hand. WinningTeam uses −1 for continuing play and −2 for a draw.
5. The result panel opens before networking. MatchSubmissionService retries the same match ID and ignores stale callbacks. Only standard Classic submits. PlaytestMetrics sends separate optional snapshots. Neither service gates the next turn.

## Change points

Edit timer and Classic target in [Configs](../Assets/Spades/Configs). Custom targets are unranked. Keep rule changes in Core and test them in EditMode. Panel construction lives in SpadesSceneBuilder.Panels.cs. The menu scene and generator must agree. The local HostAuthoritativeRoom model tests private state and seat authorization without any transport.

## Runtime ownership

SpadesGameController keeps the serialized references used by the saved scene and scene builder. It constructs five plain C# collaborators and owns match boundaries and engine subscriptions.

| Class | Responsibility |
| --- | --- |
| MainMenuPresenter | Name validation, profile setup, mode selection and crest animation |
| TurnController | One active coroutine, player input, timeout moves, bot decisions and trick resolution |
| CardTablePresenter | Hand layout, legal card highlighting, pooled views and animation timing |
| TableHudPresenter | Score tracks, seat highlights, bids, emotes and winner feedback |
| MatchResultPresenter | Result display, rematch callbacks and ranked submission eligibility |

Returning to the menu stops the turn coroutine before releasing the cards. Trick resolution can synchronously open the results panel, so the turn controller clears its coroutine handle before calling the engine.

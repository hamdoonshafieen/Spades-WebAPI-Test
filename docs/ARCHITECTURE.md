# From a tap to a score

1. The controller reads a GameModeConfig asset once per match. MatchConfig selects Classic or Quick in plain C#. The deck uses the original shuffle and filters out low ranks in Quick, preserving sprite IDs. Replay requires the mode configuration alongside recorded seeds and moves.
2. Bots receive a reused PlayerView with their own hand and public information. Human taps, bots and timeouts pass through the same legality checks. A player must follow suit and may lead spades only after spades break or when holding only spades.
3. On the fourth card the engine waits in TrickComplete. CardTablePresenter gathers the trick and returns views to the pool. TurnController then resolves it. The winner leads. At the hand boundary the engine scores the two teams.
4. A made contract earns ten times the bid plus one per extra trick. Missing costs ten times the bid. Classic Nil earns 100 for no tricks or loses 100 otherwise. Nil tricks do not help the partner. Ten bags cost 100. Quick ends after one hand. WinningTeam uses −1 for continuing play and −2 for a draw.
5. The result panel opens before networking. MatchSubmissionService retries the same match ID and ignores stale callbacks. Only standard solo Classic uses this submission path. The room records online results. PlaytestMetrics sends separate optional snapshots. Neither service gates the next turn.

## Configuration

The [mode assets](../Assets/Spades/Configs) define decision timers and the Classic target. Custom targets are unranked. The scene’s UIDocument references [Spades.uxml](../Assets/Spades/UI/Spades.uxml) and [PanelSettings.asset](../Assets/Spades/UI/PanelSettings.asset). Screen templates declare controls, including the reusable [card slots](../Assets/Spades/UI/Card.uxml). Presenters bind names once during startup and update visibility, content and animation as the game changes. The [EditMode suite](../Assets/Spades/Tests/EditMode) exercises rule changes independently of that scene.

## Runtime ownership

SpadesGameController keeps the serialized references used by the saved scene and scene builder. It owns match boundaries and engine subscriptions. The following components handle the main local flow.

| Class | Responsibility |
| --- | --- |
| [MainMenuPresenter](../Assets/Spades/Scripts/Runtime/UI/MainMenuPresenter.cs) | Name validation, profile setup, mode selection and crest animation |
| [TurnController](../Assets/Spades/Scripts/Runtime/TurnController.cs) | One active coroutine, player input, timeout moves, bot decisions and trick resolution |
| [CardTablePresenter](../Assets/Spades/Scripts/Runtime/Cards/CardTablePresenter.cs) | Hand layout, legal card highlighting, pooled views and animation timing |
| [TableHudPresenter](../Assets/Spades/Scripts/Runtime/UI/TableHudPresenter.cs) | Score tracks, seat highlights, bids, emotes and winner feedback |
| [ScoreboardView](../Assets/Spades/Scripts/Runtime/UI/ScoreboardView.cs) | Animates team totals between hands and shows the selected hand’s scoring breakdown. Browsing history leaves match totals unchanged. |
| [MatchResultPresenter](../Assets/Spades/Scripts/Runtime/UI/MatchResultPresenter.cs) | Result display, rematch callbacks and ranked submission eligibility |

[SpadesGameController](../Assets/Spades/Scripts/Runtime/SpadesGameController.cs) handles the top-bar **Menu** prompt. It pauses solo play while the prompt is open and tracks application pauses separately, so returning from the background cannot resume a paused hand prematurely. Online sessions keep processing snapshots while the prompt is open.

Confirming **Leave** disposes any online session and stops the turn coroutine before releasing the cards. Trick resolution can synchronously open the results panel, so the turn controller clears its coroutine handle before calling the engine.

## Card motion and effects

[CardView](../Assets/Spades/Scripts/Runtime/Cards/CardView.cs) controls the deal, throw, landing and collection. The card and its trail sample the same flight curve. [CardViewPool](../Assets/Spades/Scripts/Runtime/Cards/CardViewPool.cs) builds the shadow mesh once and shares it across all 18 slots. Each slot moves its own shadow as the card lifts.

[TableEffects](../Assets/Spades/Scripts/Runtime/Effects/TableEffects.cs) draws on three non-interactive UI Toolkit layers. Keep their order when editing the templates.

| Layer | What it draws |
|---|---|
| `flightTrail` in [Table.uxml](../Assets/Spades/UI/Table.uxml) | Throw trails and seat flashes behind the cards |
| `cardLight` in the same template | Landing sparks, the violet flash when spades break and the winning card’s highlight above the cards but below dialogs |
| `effects` in [Spades.uxml](../Assets/Spades/UI/Spades.uxml) | Menu glints and victory confetti above the screens |

## Chips and table ownership

[TableWallet](../Assets/Spades/Scripts/Core/TableWallet.cs) defines prices, starting funds and [match rewards](../README.md#chips-and-table-skins). Each table’s index is its saved ID and its bit position in the ownership mask. Append new designs to the catalog and add corresponding tiles to [Shop.uxml](../Assets/Spades/UI/Shop.uxml). Reordering existing entries would change which designs players own.

[TableShop](../Assets/Spades/Scripts/Runtime/UI/TableShop.cs) saves the wallet as JSON in PlayerPrefs under `Spades.TableWallet.v1`. Previewing a tile leaves the wallet unchanged. Buying a table deducts its price and equips it in one operation. Equipping an owned table costs nothing.

Solo and online results use the same reward calculation. The wallet remembers the most recently rewarded online match ID so repeated results for that match cannot pay twice. The Worker does not store balances or purchases. [Wallet tests](../Assets/Spades/Tests/EditMode/TableWalletTests.cs) cover purchases and payouts.

## Network sessions

Local play uses TurnController. [Online play](MULTIPLAYER.md) uses OnlineSession and a server-owned game clock. Both share the scene presenters. The client projects authoritative snapshots into the existing display state without running local bots, submitting local scores or resolving online tricks. The original C# HostAuthoritativeRoom remains a separate rules prototype.

## Leaderboards

[LeaderboardView](../Assets/Spades/Scripts/Runtime/UI/LeaderboardView.cs) owns loading, retry and request lifetime. Closing the modal invalidates outstanding callbacks. [Rankings.uxml](../Assets/Spades/UI/Rankings.uxml) contains all ten rows. The presenter updates their values and hides unused rows.

[Back to the project](../README.md)

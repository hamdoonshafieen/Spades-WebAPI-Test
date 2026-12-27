# How a play reaches the table

The Unity client has two sources of game state. In solo play the [C# engine](../Assets/Spades/Scripts/Core/SpadesGameEngine.cs) owns the match. In online play a [server room](../worker/src/room.js) owns it, and Unity projects incoming snapshots onto the same table. Both paths reuse the card pool and HUD.

| Decision | Solo | Online |
|---|---|---|
| Who accepts a move? | [SpadesRules](../Assets/Spades/Scripts/Core/SpadesRules.cs) and the local engine | The room checks the socket’s seat, version and deadline before applying the [JavaScript rules](../worker/src/game.js). |
| Who advances the clock? | [TurnController](../Assets/Spades/Scripts/Runtime/TurnController.cs) ticks the countdown. | The server schedules a deadline. Unity displays the time remaining. |
| What does a bot know? | A [PlayerView](../Assets/Spades/Scripts/Core/SpadesGameState.cs) contains its own hand and public information. | The server runs bots and sends each connected client only its own hand and the public table. |
| Who submits scores? | Standard Classic can submit a client-reported score. | The room writes a result for each human seat. |

## A solo trick

1. The selected [mode](../Assets/Spades/Configs) sets the turn timer and match rules. Quick keeps ranks eight through ace and the same card identifiers as Classic. Reproducing a game requires its mode, seeds and moves.
2. The engine checks a play whether it came from a tap, a bot or a timeout. A player must follow suit if able. Leading spades requires that spades have broken or that the player holds only spades.
3. After the fourth card, the engine waits in `TrickComplete`. The presenter gathers the cards and returns them to the pool. The turn controller then resolves the trick. This pause lets the UI show the winning card before the next lead.
4. At the hand boundary the engine scores both teams. A made contract earns ten times the bid plus one per extra trick. A miss costs ten times the bid. Classic also scores Nil and applies a 100-point penalty for ten bags. See the [scoring tests](../Assets/Spades/Tests/EditMode/SpadesScoringTests.cs).
5. The client shows the result before requesting a leaderboard update. [MatchSubmissionService](../Assets/Spades/Scripts/Runtime/Networking/MatchSubmissionService.cs) reuses the same match ID for retries and ignores responses belonging to an earlier game.

## Configuration

The [mode assets](../Assets/Spades/Configs) define decision timers and the Classic target. Custom targets are unranked. The scene’s UIDocument references [Spades.uxml](../Assets/Spades/UI/Spades.uxml) and [PanelSettings.asset](../Assets/Spades/UI/PanelSettings.asset). Screen templates declare controls, including the reusable [card slots](../Assets/Spades/UI/Card.uxml). Presenters bind controls by name and update visibility, content and animation as the game changes. The [EditMode suite](../Assets/Spades/Tests/EditMode) exercises rule changes independently of that scene.

## Runtime ownership

SpadesGameController keeps the serialized references used by the saved scene and scene builder. It owns match boundaries and engine subscriptions. The following components handle the main local flow.

| Class | Responsibility |
| --- | --- |
| [MainMenuPresenter](../Assets/Spades/Scripts/Runtime/UI/MainMenuPresenter.cs) | Name validation, mode selection and crest animation |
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

## Collection and ownership

[CosmeticsWallet](../Assets/Spades/Scripts/Core/CosmeticsWallet.cs) owns one balance and independent selections for tables and decks. Each catalog ID is a bit position in its ownership mask. Keep those IDs stable when adding designs.

1. [WalletStore](../Assets/Spades/Scripts/Runtime/WalletStore.cs) loads the catalog prices and the saved state from `Spades.CosmeticsWallet.v2`. On the first upgrade it imports `Spades.TableWallet.v1`, preserving the balance, tables and last rewarded match. It validates the result before writing the new key and leaves the old key intact.
2. [CollectionShop](../Assets/Spades/Scripts/Runtime/UI/CollectionShop.cs) and [DeckPreview](../Assets/Spades/Scripts/Runtime/UI/DeckPreview.cs) use the same quote for the item's price, button state and projected balance. [PurchaseDialog](../Assets/Spades/Scripts/Runtime/UI/PurchaseDialog.cs) clears its pending action before invoking it. The wallet checks affordability and ownership again at confirmation.
3. The wallet passes a copy of the proposed state to its save callback. If the callback throws, the in-memory balance, ownership and reward history remain unchanged. Tests can simulate that failure without accessing PlayerPrefs.
4. [SpadesGameController.ShowTable](../Assets/Spades/Scripts/Runtime/SpadesGameController.cs) applies the selected table and deck at match start. Both solo and online matches follow this path.

The [deck catalog](../Assets/Spades/Art/Decks/Catalog.asset) references nine definitions and the unlock sound. Each definition supplies a permanent ID, price, rarity, front, back, four center symbols, ink colors and effect settings. The smaller suit in the corner uses a solid silhouette to stay readable in the fan. [DeckPreview](../Assets/Spades/Scripts/Runtime/UI/DeckPreview.cs) previews a separate selection. Only confirming a purchase or equipping an owned deck changes gameplay.

Solo and online results use the same reward calculation. The wallet remembers the most recently rewarded online match ID so repeated results for that match cannot pay twice. The Worker does not store balances or purchases. This device-local wallet is suitable for cosmetic rewards. It cannot enforce ownership across devices or prevent local save edits. [Wallet tests](../Assets/Spades/Tests/EditMode/CosmeticsWalletTests.cs) cover purchases and payouts.

## Network sessions

[OnlineSession](../Assets/Spades/Scripts/Runtime/Networking/OnlineSession.cs) uses [snapshot transitions](MULTIPLAYER.md#reconnection-and-results) to decide whether to animate one move or restore a hand. The earlier [C# host model](../Assets/Spades/Scripts/Core/HostAuthoritativeRoom.cs) remains a separate rules prototype.

The tradeoff is maintaining rules in two languages. A scoring change needs coverage in both the [C# tests](../Assets/Spades/Tests/EditMode) and [Worker tests](../worker/test/online.test.js). Running the suites separately does not guarantee identical results for every possible hand.

## Leaderboards

[LeaderboardView](../Assets/Spades/Scripts/Runtime/UI/LeaderboardView.cs) owns loading, retry and request lifetime. Closing the modal invalidates outstanding callbacks. [Rankings.uxml](../Assets/Spades/UI/Rankings.uxml) contains all ten rows. The presenter updates their values and hides unused rows.

[Back to the project](../README.md)

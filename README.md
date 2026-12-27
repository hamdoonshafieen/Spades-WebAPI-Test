# Spades | Unity mobile card game

**How much of partnership Spades can fit into seven tricks?** This portrait mobile prototype puts a full match and a single-hand variant on the same table. Both support solo play with three bots, public matchmaking and private rooms.

I built the first playable version in approximately **three hours**, including the rules, bots, touch controls, audio and a leaderboard. I added Quick Spades, online rooms and optional playtest metrics in later iterations.

**Unity 6000.7.0f1 · C# · UI Toolkit · URP · DOTween · WebSockets · Cloudflare Workers · D1**

[Main menu preview](docs/main-menu.png) · [Design case study](docs/CASE_STUDY.md) · [AI-assisted development](docs/AI_WORKFLOW.md) · [C# architecture](docs/ARCHITECTURE.md) · [Multiplayer](docs/MULTIPLAYER.md) · [Android build](docs/HANDOFF.md)

## Play a hand

Open [Spades.unity](Assets/Spades/Scenes/Spades.unity) in Unity and press **Play** in portrait orientation. Tap your portrait to change it or edit your name beside it. Choose **Play Online** for matchmaking and private rooms, or pick **Classic** or **Quick** under **Play Solo** to play with bots. Quick takes one hand.

The bottom row lets you open the **Table Shop**, check the **Leaderboard** or toggle sound. The shop icon previews your equipped table. The leaderboard has separate tabs for Solo Classic, Online Classic and Online Quick.

1. Bid how many tricks you expect to win. Your partner sits opposite you.
2. Tap a highlighted card. Follow the led suit when possible. Spades trump the other suits.
3. Tap **Scores** to review the scoring rules or browse completed hands. At the end of a match, **Play Again** starts another local match or casts a rematch vote online.

Between Classic hands, the scoreboard shows both teams’ updated totals, bags and lead. Use the arrows to compare tricks, bids, contract points, Nil and bag penalties across hands. Tap **Next Hand** in solo play. Online, the next hand starts automatically.

Tap **Menu** during play to choose **Keep Playing** or **Leave**. Solo play pauses while you decide. Online, the [server clock](docs/MULTIPLAYER.md) keeps running, even with the scoreboard or leave prompt open.

For multiplayer, choose **Play Online**, select the mode and tap **Find Match**. A full table starts immediately. Bots fill open seats after 15 seconds. **Create Private Room** gives friends an eight-character invite code.

| Rule | Classic | Quick |
|---|---|---|
| Deck | 52 cards | 28 cards, 8 through Ace |
| Match | First to 250 points, ties continue | One hand, draws allowed |
| Decision time | 20 seconds | 10 seconds |
| Bidding | Nil through 13 | At least one each, seven per team at most |
| Rankings | Local and online, scored separately | Online only |

## Chips and table skins

Tap your chip balance or **Table Shop** on the main menu to preview nine tables. Classic is free. You start with **300 chips**, enough for Jade Lotus (200) or Ruby Club (300). Select a design to see its price and the balance you would have left. **Buy & Equip** unlocks it immediately. Switching between owned tables is free.

| Completed match | Win | Loss or draw |
|---|---:|---:|
| Quick | 50 chips | 25 chips |
| Classic | 200 chips | 100 chips |

The chip stack beside your name shows your current balance. Solo and online matches pay the same rewards. Leaving early earns nothing. The results screen shows your reward. Chips, purchases and the equipped table are saved on this device and shared across nicknames. Clearing app data resets them. Skins change only your view of the table.

## Editing the interface

Open [Spades.uxml](Assets/Spades/UI/Spades.uxml) in UI Builder to see the document hierarchy. Each screen has its own UXML template in [Assets/Spades/UI](Assets/Spades/UI). Edit shared styles in [Spades.uss](Assets/Spades/UI/Spades.uss). The [handoff](docs/HANDOFF.md) covers previewing screens and testing changes.

## Engineering highlights

- **Game design.** Across 1,000 paired deals, the [Quick bidding policy](docs/EXPERIMENTS.md) reduced missed bot contracts from 58.4% to 36.6%. The comparison holds the deals and card-play logic constant.
- **Unity.** A [plain C# engine](Assets/Spades/Scripts/Core/SpadesGameEngine.cs) handles local rules. Local and online sessions share [pooled card views](Assets/Spades/Scripts/Runtime/Cards/CardTablePresenter.cs), the HUD and [mobile rendering settings](docs/PERFORMANCE.md).
- **Card motion.** Cards lift, follow a curved path and settle onto the felt. A moving highlight marks the winning card before the trick stacks and slides toward the winner. Preview the [table effects](docs/ARCHITECTURE.md#card-motion-and-effects) in Play Mode.
- **Multiplayer.** The [room server](worker/src/gameRoom.js) validates moves, schedules turns and sends each guest a private view. The [backend](worker/README.md) keeps server-scored rankings separate from self-reported local scores.
- **Iteration.** [Optional metrics](docs/PLAYTESTS.md) capture time to first action, completion and immediate replay. [CI](.github/workflows/checks.yml) exercises the rules, SQLite queries, WebSocket sessions and source packaging.

Earlier builds were tested on an Android phone and tablet. The current card effects have been checked in Unity Play Mode. Android verification is pending.

## Demo data

The saved scene points to a demo service. Local Classic submits a nickname, portrait ID and match summary on completion. Online rankings group guests by nickname. Playtest recording is off by default. For offline play, clear **Base Url** on **SpadesServices → SpadesApiClient**.

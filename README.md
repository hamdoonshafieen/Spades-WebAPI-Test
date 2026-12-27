# Spades · Unity mobile card game

A four-player partnership game for Android with solo bots, public matchmaking and private rooms. **Classic** plays to 250 points. **Quick** keeps the same partnerships and trump rules but gives each player seven cards and one hand to win.

**[Download Spades for Android · APK · 61 MiB](https://github.com/hamdoonshafieen/Spades-WebAPI-Test/raw/refs/heads/main/downloads/Spades.apk)**<br>
Android 8.0+ · ARM64 and ARMv7 · Debug-signed demo v1.0 · [SHA-256](https://github.com/hamdoonshafieen/Spades-WebAPI-Test/blob/main/downloads/Spades.apk.sha256)

**[▶ Android gameplay · 54 seconds · MP4](docs/media/spades-android.mp4)** · [Try a hand](#try-a-hand) · [Engineering walkthrough](#engineering-walkthrough)

<p align="center">
  <a href="docs/media/main-menu.jpg"><img src="docs/media/main-menu.jpg" width="30%" alt="Android home screen with online and solo modes"></a>
  <a href="docs/media/spades-android.mp4"><img src="docs/media/preview.webp" width="30%" alt="Eight seconds of Android gameplay. Open the full recording"></a>
  <a href="docs/media/follow-suit.jpg"><img src="docs/media/follow-suit.jpg" width="30%" alt="Spades broken with legal cards highlighted"></a>
</p>

<details>
<summary>More screenshots · Trick results, leaderboard and deck collection</summary>

<p align="center">
  <a href="docs/media/ruby-table.jpg"><img src="docs/media/ruby-table.jpg" width="30%" alt="Following clubs on the red table"></a>
  <a href="docs/media/trick-result.jpg"><img src="docs/media/trick-result.jpg" width="30%" alt="West wins a trick of diamonds"></a>
  <a href="docs/media/trick-win.jpg"><img src="docs/media/trick-win.jpg" width="30%" alt="Partner collects a trick"></a>
</p>
<p align="center">
  <a href="docs/media/leaderboard.jpg"><img src="docs/media/leaderboard.jpg" width="30%" alt="Leaderboard with scores and wins"></a>
  <a href="docs/decks.png"><img src="docs/decks.png" width="30%" alt="Deck collection in the Unity Editor"></a>
</p>

</details>

I built the Unity 6 client (C#, UI Toolkit, DOTween) and a Cloudflare backend (Workers, WebSockets, D1) with [AI-assisted development](docs/AI_WORKFLOW.md). The main engineering challenge was keeping a familiar table across two execution models. In solo play, C# resolves each trick locally. Online, a Durable Object validates moves, owns the clock and sends each player a private view.

[Design case study](docs/CASE_STUDY.md) · [Architecture](docs/ARCHITECTURE.md) · [Multiplayer](docs/MULTIPLAYER.md) · [Build and tests](docs/HANDOFF.md) · [Backend](worker/README.md)

## Try a hand

**On Android**, open the downloaded APK and follow the installation prompts. Choose **Play Solo → Quick** for a seven-trick game. Standard solo Classic games submit your nickname, portrait ID and match summary to the demo service.

**In the Unity Editor**

1. Open the repository root in **Unity 6000.7.0f1** and load [Spades.unity](Assets/Spades/Scenes/Spades.unity). Use a portrait Game view.
2. For offline play, clear **Base Url** on **SpadesServices → SpadesApiClient** before pressing **Play**. The saved scene points to a demo service. Completed standard solo Classic games submit a nickname, portrait ID and match summary by default. Optional playtest recording is off.
3. Choose **Play Solo → Quick**. Bid the tricks you expect to take, then play a highlighted card. Your partner sits opposite you. Open **Scores** to check the scoring rules.

For a second pass, try **Play Online → Create Private Room** with the backend enabled. Invite a second player or start with bots. In **Collection**, preview a deck against the equipped table, flip a card and try its landing effect. [Full play guide](docs/PLAYING.md)

## Engineering walkthrough

| Question | Implementation | Evidence |
|---|---|---|
| What happens when the first partner wants all seven tricks? | [Quick bid limits](Assets/Spades/Scripts/Core/GameTypes.cs) reserve one for the partner who still has to bid. | [Bidding and simulation tests](Assets/Spades/Tests/EditMode/QuickTests.cs) |
| What if a reconnect skips two plays? | [Snapshot classification](Assets/Spades/Scripts/Core/OnlineSnapshot.cs) tells the [session](Assets/Spades/Scripts/Runtime/Networking/OnlineSession.cs) when to restore the table. | [Transition tests](Assets/Spades/Tests/EditMode/OnlineSnapshotTests.cs) and [four-client WebSocket test](worker/integration/sockets.js) |
| Can a second tap charge for the same deck twice? | The [dialog](Assets/Spades/Scripts/Runtime/UI/PurchaseDialog.cs) consumes its pending action once. The [wallet](Assets/Spades/Scripts/Core/CosmeticsWallet.cs) rechecks price and ownership before saving. | [Purchase, migration and retry tests](Assets/Spades/Tests/EditMode/CosmeticsWalletTests.cs) |
| How are cards animated on mobile? | [UI Toolkit templates](Assets/Spades/UI/Table.uxml) define 18 reusable slots. [Card motion](Assets/Spades/Scripts/Runtime/Cards/CardView.cs) and the trail sample the same flight curve. | [Rendering decisions and measurements](docs/PERFORMANCE.md) |

### A design decision measured in simulation

On **1,000 paired Quick deals**, the Classic bid estimate missed 1,139 of 2,000 team contracts. The Quick estimate missed 732. Both runs used the same deals and card-play policy. The difference was **407 fewer misses**. Lower bids can also leave points on the table, so the [experiment](docs/EXPERIMENTS.md) measures bidding behavior. The [playtest plan](docs/PLAYTESTS.md) covers player comprehension and replay.

## Verify the project

The [C# core](Assets/Spades/Scripts/Core/Spades.Core.asmdef) has no Unity engine dependency. With .NET 8, run the rules, bots, wallet and snapshot tests from the repository root.

```sh
dotnet test scripts/CoreTests.csproj --configuration Release
```

The [CI workflow](.github/workflows/checks.yml) also runs Worker tests, a local WebSocket scenario and a source packaging check. [Setup and Android build instructions](docs/HANDOFF.md) include the exact commands.

## Scope and limits

- **Authority.** Online rooms calculate scores from accepted moves. Solo Classic scores are self-reported and ranked separately. Guests with identical names share a leaderboard entry.
- **Persistence.** Chips and cosmetics live in PlayerPrefs on one device. There is no account sync or protection against local save edits.
- **Validation.** The latest review covered Unity Edit Mode, Play Mode, Android C# compilation and local Worker tests. Earlier builds ran on an Android phone and tablet. The latest client still needs a physical-device pass, particularly reconnects across network changes.

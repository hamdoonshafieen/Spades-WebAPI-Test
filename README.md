# Spades • Unity mobile prototype

**Can a seven-trick game keep the decisions that make partnership Spades interesting?** Play a full match or try a single hand against three bots. The initial playable prototype took approximately three hours. Quick Spades, instrumentation and follow-up validation came later.

[Design case study](docs/CASE_STUDY.md) · [Bot experiment](docs/EXPERIMENTS.md) · [AI workflow](docs/AI_WORKFLOW.md) · [Code tour](docs/ARCHITECTURE.md) · [Handoff](docs/HANDOFF.md)

| | Classic | Quick |
|---|---|---|
| Deck | 52 cards | 28 cards, 8 through Ace |
| Goal | First to 250, ties continue | Highest score after seven tricks, draws allowed |
| Decision timer | 20 seconds | 10 seconds |
| Bids | 0 (Nil) through 13 | Positive bids, team total at most seven |
| Results | Public leaderboard when configured | Unranked |

## Play

1. Open the project with Unity **6000.7.0f1**, load [Spades.unity](Assets/Spades/Scenes/Spades.unity) and press Play in portrait orientation.
2. Choose a portrait and nickname, then select a mode. Your partner sits opposite. Bid how many tricks you expect to win.
3. Tap a highlighted card. Follow the led suit when possible. Spades trump other suits. The timer selects a move if you run out of time.
4. Open **Scores** for scoring help and hand history. **Play Again** starts a new match in the same mode.

The saved scene points to a demo Worker. Classic sends your nickname and match summary on completion. For offline play clear **Base Url** on SpadesServices → SpadesApiClient. Playtest recording is off by default. There is no cross-device multiplayer.

## Review the implementation

- [Engine](Assets/Spades/Scripts/Core/SpadesGameEngine.cs) and [bot](Assets/Spades/Scripts/Core/SpadesBot.cs) use plain C# with seeded deals and private player views.
- [Mode assets](Assets/Spades/Configs) supply timers and rules to a shared [controller](Assets/Spades/Scripts/Runtime/SpadesGameController.cs).
- [Quick tests](Assets/Spades/Tests/EditMode/QuickTests.cs) compare bidding policies over the same 1,000 deals.
- [Worker](worker/README.md) handles result retries, rankings and optional playtest summaries. Scores are self-reported. Anyone can fabricate a result, and identical names share a ranking.
- [Playtest protocol](docs/PLAYTESTS.md) and [profiling plan](docs/PERFORMANCE.md) separate measured results from open questions.

## Verification

Run EditMode tests in Unity Test Runner or use `dotnet test scripts/CoreTests.csproj` with .NET 8 for the engine suite. Run `npm test --prefix worker` with Node 24. [CI](.github/workflows/checks.yml) also checks the review archive.

The four assemblies compiled with Unity's Roslyn toolchain. A standalone Mono harness passed 29 NUnit methods. Eight Worker and reporting tests passed with in-memory SQLite and Node. Editor import, Play Mode, Android packaging, physical-device profiling and external playtests still need verification. See [build and handoff instructions](docs/HANDOFF.md).

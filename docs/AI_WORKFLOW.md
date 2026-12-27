# AI-assisted development

I used AI coding agents for implementation, debugging, test design, documentation and visual iteration. I also used image generation for the [illustrated decks](../Assets/Spades/Art/Decks) and [chip stack](../Assets/Spades/Art/UI/chip_stack.png). The project includes generated code and artwork. The examples below show how I checked the results and where the checks stop.

## From a failed deal to a rule

Quick gives each player seven cards and requires a positive bid. An early simulation exposed an impossible contract. If the first partner bids seven, the other partner must bid at least one, leaving a team committed to eight tricks.

The [shared bid limit](../Assets/Spades/Scripts/Core/GameTypes.cs) reserves a trick for an uncommitted partner. [QuickTests](../Assets/Spades/Tests/EditMode/QuickTests.cs) checks both ends of that rule. The first player cannot bid seven. After a bid of six, their partner can bid one but cannot bid two.

## Checks on generated changes

| Failure mode | Decision | Evidence |
|---|---|---|
| A second tap charges twice | Consume the pending action once and recheck ownership before deducting chips. | [Wallet tests](../Assets/Spades/Tests/EditMode/CosmeticsWalletTests.cs) |
| A retry duplicates a score | Reuse the match ID and enforce uniqueness in SQLite. | [HTTP and database tests](../worker/test/api.test.js) |
| A client resumes the wrong seat | Bind moves to a socket and associate the returning guest with the original seat. | [Four-client WebSocket test](../worker/integration/sockets.js) |
| A UI edit breaks scene wiring | Validate the catalog, screen names, card slots and serialized references. | [Scene validation](../Assets/Spades/Scripts/Editor/SpadesSceneBuilder.cs) |
| A reported result drifts from the code | Rerun the seeded comparison and identify the runtime alongside the measured result. | [Experiment and reproduction steps](EXPERIMENTS.md) |

## Visual review

A detailed suit symbol works at the center of a card, but a thirteen-card fan exposes little of each face. The [card view](../Assets/Spades/Scripts/Runtime/Cards/CardView.cs) uses solid corner silhouettes and reserves contrast behind the rank on patterned cards. Play Mode checks included light and dark decks, portrait selection and purchase confirmation. The [device checklist](HANDOFF.md#ui-checks-before-an-android-build) covers the next Android pass.

[Back to the project](../README.md)

# AI-assisted development

I used AI coding agents for implementation, debugging, test design and visual iteration. I kept design decisions tied to examples I could reproduce, from a single illegal bid to a full match replay.

## A rule change across several layers

Quick Spades changed the deck, bidding, timer and end condition. The implementation touched the plain C# engine, mode assets, saved scene and scene generator. A seeded simulation exposed a team bidding more tricks than the deck allowed.

I turned that failure into two cases in [QuickTests.cs](../Assets/Spades/Tests/EditMode/QuickTests.cs). The opening bidder must leave room for a partner. Once the first bid is known, the partner can bid only the remaining capacity. Replaying the same 1,000 deals then isolated the effect of the [new bidding estimate](EXPERIMENTS.md).

## Reviewing generated changes

| Risk | Engineering decision | Evidence |
|---|---|---|
| A new deal could replace a live hand | Restrict redeals to valid hand boundaries | [Engine regression tests](../Assets/Spades/Tests/EditMode) |
| A lost response could duplicate a score | Reuse the match ID and let a unique database key decide the first write | [SQLite API cases](../worker/test/api.test.js) |
| A reconnect could expose the wrong hand | Bind a seat to its connection and send a private snapshot | [Four-client WebSocket scenario](../worker/integration/sockets.js) |
| Generated scene changes could lose UI document references | Validate serialized references when building the scene | [Scene builder](../Assets/Spades/Scripts/Editor/SpadesSceneBuilder.cs) |

## Game feel

I reviewed the timing of the deal, the distinction between a normal capture and a trump win, and whether card sounds matched the action. Early impacts sounded metallic or drum-like. The revised cues distinguish dealing, playing and collecting cards. Local interaction checks covered the Unity Editor, an Android phone and an Android tablet.

[Back to the project](../README.md)

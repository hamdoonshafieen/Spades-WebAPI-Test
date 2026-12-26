# AI development log

The brief was to build a portrait Spades demo with deterministic rules, bots, a mobile UI and a leaderboard. AI assisted with implementation, debugging, visual iteration and test design. The table records concrete corrections and how they were checked.

| Area | Problem found | Correction and evidence |
| --- | --- | --- |
| Game flow | Starting another hand could replace a hand in progress. | Guarded the hand boundary. Tests cover illegal redeals and manual resolution after the fourth card. |
| Seat ownership | An empty identifier could claim a bot seat through disconnect and rejoin. | Restricted disconnects to human seats and added a regression test. |
| Unity setup | A RectTransform activation call failed compilation. The saved pool later contained a null prefab reference. | Corrected the call, linked the persistent prefab and added validation before saving and after reopening the scene. Checked serialized component IDs. |
| Touch and animation | Illegal cards remained tappable and the timer could run behind the scoreboard. | Disabled illegal buttons and paused decisions while scores are open. Tested in the Unity Editor, on an Android phone and on an Android tablet. |
| Audio and effects | The deal used a single cue and all impacts looked alike. | Timed mixed card sounds to individual movements and separated impact, trump, capture and celebration effects. Checked sample peaks and geometry outside Unity. |
| API | A retry after a lost response could report failure despite a stored result. | Added idempotent writes and tested retries, conflicting IDs, validation and ranking against SQLite. |
| Project cleanup | One star texture pulled an entire third-party effects pack into the source tree. | Replaced the texture with shader geometry, removed the pack and checked the remaining asset links. |

## Review loop

The visual brief evolved through feedback on suit silhouettes, menu icon detail, portraits and the weight of card sounds. The developer rejected impacts that sounded like drums or metal. Check the revised deal, capture and trump sounds on a phone speaker before accepting the mix.

For Quick, the agent changed the engine, serialized scene and editor generator together. A seeded simulation exposed impossible team bids. The fix now has regression coverage for both the first bidder and their partner. A replay of the same deals compared the two estimates. See [results](EXPERIMENTS.md).

The standalone harness and Worker tests verify logic. They cannot establish touch comfort, readability or player preference. Unity batch startup encountered a project lock and the isolated retry encountered licensing IPC and Package Manager network errors. Device testing covered the Android phone and tablet. External player feedback is still pending.

# Shortening a partnership game

The initial brief was a portrait Spades game that one person could play immediately. The first playable version took approximately three hours by the developer’s estimate. It combined a seeded rules engine, three bots, touch UI, portraits, audio, card feedback and a lightweight leaderboard.

## Follow-up iteration

A full match can take several hands before the first result. Quick keeps the partnership, bidding and trump decisions while reducing the time to the first score. The shared engine lets us compare both modes with the same controls and presentation.

A simulated room screen implied real multiplayer. Removing it made space for Quick. The isolated seat ownership and reconnect model remains available for technical review. Matchmaking, accounts and progression can wait until playtests establish a reason to extend the session.

The 28-card deck changes how often players run out of a suit. A [paired bot comparison](EXPERIMENTS.md) exposed overbidding. The new heuristic reduced missed contracts. A player could still find the shorter game too random, so the next decision depends on [human observation](PLAYTESTS.md).

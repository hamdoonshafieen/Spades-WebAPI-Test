# Designing a shorter game of Spades

A player can make a good bid, cooperate with a partner and win a decisive trick long before a Classic match reaches 250 points. I wanted a player to experience that entire sequence in one sitting, including the result and the choice to replay.

## First playable

I started with a four-seat table that one person could play immediately. Three bots removed the wait for other players. Seeded deals let me reproduce a hand while adjusting legal-card highlights, the bid picker and the timing of trick collection. The first playable took approximately three hours.

## What changed in Quick

I kept partnerships, following suit and the timing of trump plays. Removing ranks below eight left seven cards per player. A ten-second clock and a single scoring round shortened the path to a result. Keeping the controls and table layout consistent made the two formats easy to compare.

One design problem appeared immediately. If the first partner bids seven and the second must bid at least one, the team has promised eight tricks in a seven-trick game. The rules now reserve one trick for an uncommitted partner. The bid picker and bots use the same limit.

The smaller deck also changed the value of strong side suits. A [paired simulation](EXPERIMENTS.md) led me to keep a separate Quick bid estimate. [Session metrics](PLAYTESTS.md) address the separate question of whether players finish and choose another hand.

## From solo to social

[Online rooms](MULTIPLAYER.md) preserve the solo table layout. Every guest sees their own hand at the bottom and their partner opposite. Public matchmaking fills empty seats with bots after 15 seconds. Private rooms give friends longer to join and let the host start early.

[Back to the project](../README.md)

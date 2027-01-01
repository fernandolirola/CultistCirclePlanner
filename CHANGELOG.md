# Changelog

## 1.1.1

- Fixed the buy button staying grey with "Buying works in the hideout" while you were in the hideout.

## 1.1.0

- Now works on 5.0. On 4.1, keep using 1.0.3.

## 1.0.3

- Fixed bought items losing their "bought" mark when you closed the window or restarted the game. They now stay marked until the ritual starts.
- Fixed purchases that went through being marked as failed when the server was slow to answer, which made "Try again" buy a replacement.

## 1.0.2

- Guard against a missing inventory controller when placing items and a missing circle template when reading grid rules.
- Remove unused parameters and state, and use one logger field consistently. Client and server now build with zero warnings.

- The hideout toolbar button's blue highlight now follows whether the window is open, so closing the window with Esc or another control clears it too.

## 1.0.1

- The Cultist Circle button now sits with the other hideout buttons when Vertical Hideout is installed, instead of on top of the area list. Thanks to Recker for reporting it and testing the fix.

## 1.0.0

First release. Split out of zezinho's Shopping List.

- Optimizer: pick the ritual time and a safety level, get the cheapest items from traders and the flea market that reach it, with the chance of each time.
- Three options per plan, skip and ban per item, optional use of junk from your stash, safe flea offers.
- Buys with live status and a retry, then moves the items into the circle.
- Recipes with inputs, rewards, times, cost, value and profit.
- Results: the roll, tier and rewards of each ritual, and the profit or loss.
- Excluded items, editable in the window and in `circle-exclusions.json`.
- Follows other mods' circle settings (Cultist Circle Improvements, SVM) because it reads them live.
- Only appears once the hideout's Cultist Circle is built. English and Portuguese.

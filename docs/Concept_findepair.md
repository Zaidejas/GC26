# Emo Party — Concept

**Find the pair, 2000s emo edition.** A short, calm memory game with original neon illustrations of mid-2000s emo culture.

## Idea

The player turns over cards two at a time and looks for matching pictures. Twelve cards lie face down on a cork notice board; every card is an object an emo teenager of 2006 would own: an emo kitty with a side fringe, an emo bear, a Polaroid camera, an MP3 player with heart-shaped earphones, an energy drink and a pink bow skull. A found pair bursts into pink sparkles and vanishes. When all six pairs are gone, the player gets 1–3 stars and tries to beat their record.

You can't lose: the only opponent is your own best result. The mood is cozy and self-ironic, not gloomy.

## Genre

Casual puzzle, memory game ("Find the Pair"). One round lasts 1–3 minutes.

## Platform

- **Android** (main target), portrait orientation, one-finger tap controls.
- **Windows** standalone build for testing and presentation.
- Unity 6 (6000.5), C#. One of the mini-games in the GC26 collection; it also runs on its own.
- A browser prototype (HTML/JS) was made first to test the rules and the look.

## Audience

- Teenagers 12+ who like short, cute, stylish phone games.
- Adults 25–35 who were teenagers in the 2000s and enjoy the nostalgia: fringes, MP3 players, "XOXO 2006".

## What makes it special

- All 7 card pictures and both backgrounds are drawn by the author; no third-party art.
- Neon "emo party" style: pink, violet and cyan glow on a dark brick wall and a cork board.
- Satisfying feedback on every tap: flip animation, sparkle burst, sounds generated in code, vibration.
- Fair scoring: stars depend on moves (6 is perfect), the record keeps both moves and time.

## Core loop

Tap a card → tap a second card → match (sparkles, pair vanishes) or miss (cards turn back) → repeat until the board is empty → stars and record → play again.

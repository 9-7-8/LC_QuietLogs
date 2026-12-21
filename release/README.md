# Quiet Logs

**Your log, without the puma's running commentary.**

The game's puma writes a debug line for almost everything it thinks: every tree it looks at, every distance it measures, every time it settles in a tree. In one play session that was over 140,000 lines in ten minutes. The hoarding bug adds "Setting target object and going towards it." each time it picks an item, again and again when it can't reach one.

Quiet Logs mutes just those lines, so the log is small again and the lines that matter are easy to find.

## What it mutes
- **The puma:** every plain debug line it writes, such as "Get end target tree", "tree 3 distance" and "Set puma tree mode to idle".
- **The hoarding bug:** only "Setting target object and going towards it."

## What it never touches
- Warnings and errors, from the puma, the hoarding bug or anything else.
- Any other mod's lines, including lines another mod adds to these creatures.
- How the creatures behave: only the writing of the line is skipped.

## Settings
Both are on by default, take effect at once, and show in LethalConfig if you have it.

| Setting | What it does |
|---|---|
| `MutePuma` | Mutes the puma's debug lines |
| `MuteHoarderBug` | Mutes the hoarding bug's "Setting target object" line |

## Playing together
Client-side: it only changes your own log. Other players don't need it.

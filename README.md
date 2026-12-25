# Quiet Logs

**Your log, without the puma's running commentary.**

The game's puma writes a debug line for almost everything it thinks: every tree it looks at, every distance it measures,
every time it settles in a tree. In one play session that was over 140,000 lines in ten minutes. The hoarding bug adds
"Setting target object and going towards it." each time it picks an item, again and again when it can't reach one.

Quiet Logs mutes those lines and nothing else, so the log is small again and the lines that matter are easy to find.

## What you get

- **The puma is muted:** every plain debug line it writes, such as "Get end target tree", "tree 3 distance" and
  "Set puma tree mode to idle".
- **The hoarding bug is muted:** only "Setting target object and going towards it."
- **Warnings and errors stay**, from the puma, the hoarding bug or anything else.
- **Other mods' lines stay**, including lines another mod adds to these creatures.
- **The creatures behave the same.** Only the writing of the line is skipped.

## What it needs

- Lethal Company v81 and BepInEx 5.
- Client-side: it only changes your own log. Other players don't need it.
- Works with [LethalConfig](https://thunderstore.io/c/lethal-company/p/AinaVT/LethalConfig/) (settings in game). Not required.

## Settings

In `BepInEx/config/nine78.quietlogs.cfg`, or in LethalConfig's menu in game. Both are on by default and take effect at once.

| Setting | What it does |
|---|---|
| `MutePuma` | Mutes the puma's debug lines |
| `MuteHoarderBug` | Mutes the hoarding bug's "Setting target object" line |

## Install

With a mod manager, or unzip the release into the game folder so the DLL lands in `BepInEx/plugins/QuietLogs`.

## Known limits

It is made for v81. If a game update moves these lines, the mod says so in the log at startup.

## Testing

It builds, and the lines it finds match the v81 game code. It has not been run in the game yet.

## Licence

GPL-3.0 ([LICENSE](https://github.com/9-7-8/LC_QuietLogs/blob/HEAD/LICENSE)).

Developer notes: [DEVELOPERS.md](https://github.com/9-7-8/LC_QuietLogs/blob/HEAD/DEVELOPERS.md).

# Quiet Logs (Lethal Company mod)

Mutes the game's own debug spam from the puma (`PumaAI`) and the hoarding bug (`HoarderBugAI`'s "Setting target object and going towards it."). Warnings, errors and other mods' lines are never touched. Client-side; BepInEx 5; GUID `nine78.quietlogs`. The Thunderstore page text is in [release/README.md](release/README.md).

## Why
In a v81 play session the puma wrote over 140,000 debug lines in ten minutes ("Get end target tree", "tree N distance", "Set puma tree mode to idle", ...), and hoarding bugs that couldn't reach an item wrote "HoarderBug(Clone): Setting target object and going towards it." thousands of times. These are plain `Debug.Log` lines left in the game's code; they slow logging and bury real problems. The owner asked for exactly these lines to be muted.

Existing mods didn't fit. LogNeuter can't mute `Debug.Log(message, context)` calls: it has no two-argument replacement, so 27 of the puma's lines got through. LogSpamFilter has no settings and filters every log line against a fixed list, which also hides real warnings and errors (the puma's own error among them) and short lines from any mod.

## How it works
One file of logic, [src/QuietLogs/Plugin.cs](src/QuietLogs/Plugin.cs):

- At startup, `Mute.Apply` walks every method of `PumaAI`, and of its nested types (lambdas, coroutines), that has a body, and reads its IL (`PatchProcessor.ReadMethodBody`). Each method that calls `UnityEngine.Debug.Log(object)` or `Debug.Log(object, UnityEngine.Object)` gets a Harmony transpiler. For the hoarding bug, only `HoarderBugAI.SetGoTowardsTargetObject` is patched.
- The transpiler swaps the target of each of those calls for one of ours (`Mute.Puma1/Puma2`, `Mute.Hoarder1/Hoarder2`). It keeps the same instruction, so its labels and exception blocks stay. Ours writes the line only when its setting is off, so the settings work live.
- Every other `Debug` call is left alone: `LogWarning`, `LogError`, `LogException`, `LogFormat`, `DrawLine`, `DrawRay`. So is everything else in the method.
- The transpilers run at `Priority.First`, before any other mod's transpiler on the same method. A `Debug.Log` another mod adds there is never muted. Prefixes and postfixes from other mods are unaffected.
- The log at startup names each patched method and how many calls it muted, then the totals. It warns if the totals differ from v81's (116 puma calls in 27 methods; 1 hoarding bug call), so a game update that moves the lines shows up.

### Patched methods (v81)
`PumaAI`: RemoveTree 1, Start 3, GetTargetTree 3, GetEndTargetTree 9, ChooseTargetTree 4, DoAIInterval 4, ChooseClosestNodeToPlayer 1, ChooseClosestNodeToPositionPuma 6, PathIsIntersectedByLineOfSightPuma 4, StartLeapToTree 20, StartTreeDropOnLocalClient 7, StartTreeClimbRpc 1, StartTreeClimbOnLocalClient 7, DetectNoise 7, PingAttention 1, PingPumaAttentionRpc 1, IsPlayerThreatening 1, UpdatePlayerKnowledge 1, Update 21, AnimationEventA 1, CalculateAnimationDirection 1, SyncMovementVelocityRpc 1, SyncStalkingFrozenRpc 2, SyncStalkingChargeRpc 1, SyncHidingQuicklyRpc 1, RunTreeMode 6, EndDroppingDownAnimationOnLocalClient 1 (116 in all).
`HoarderBugAI`: SetGoTowardsTargetObject 1.

These counts were read from the v81 `Assembly-CSharp.dll` IL before writing the mod. The mod finds them itself at run time; nothing is hard-coded except the two totals it compares against.

## Settings
`BepInEx/config/nine78.quietlogs.cfg`, section `[General]`. Both are on by default and live. LethalConfig (soft dependency) shows them.

| Key | Default | What |
|---|---|---|
| `MutePuma` | true | Mute `PumaAI`'s `Debug.Log` lines |
| `MuteHoarderBug` | true | Mute `HoarderBugAI.SetGoTowardsTargetObject`'s line |

## Multiplayer
Client-side only: each player's own log. Nothing is sent over the network, and nothing about the creatures' behaviour changes. The message text is still built, and only the writing is skipped.

## Building
`dotnet build -c Release src/QuietLogs`. Point `GameManaged`, `Profile` (a BepInEx profile, for `BepInEx.dll` and `0Harmony.dll`) and `LethalConfigDll` at your files with `-p:` or a git-ignored `src/QuietLogs/QuietLogs.csproj.user`. Add `PathMap` so no local path ends up in the DLL. `python -I tools/package_release.py` builds and makes the Thunderstore zip. `python -I tools/make_icon.py` draws the icon.

## Testing
0.1.0 builds, and its call counts match the v81 IL. **It has not been run in the game yet.**

The planned check:
1. In a light profile with Blame Finder, read the startup lines: "Puma: 116 debug lines muted in 27 methods (v81 has 116)" and "Hoarding bug: 1 debug line muted in SetGoTowardsTargetObject (v81 has 1)", with no "Couldn't patch" or "isn't what this was made for" warnings.
2. On a moon with a puma, and with a hoarding bug near an item it can't reach, the log has no puma debug lines and no "Setting target object" lines.
3. Turning `MutePuma` off in LethalConfig brings the puma lines back at once.
4. No new errors appear.

## Licence
GPL-3.0 (see [LICENSE](LICENSE)).

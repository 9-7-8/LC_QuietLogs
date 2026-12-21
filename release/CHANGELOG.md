# Changelog

## 0.1.0
- First version: mutes the game's own debug lines from the puma (all 116 plain `Debug.Log` lines in `PumaAI`, in 27 methods) and the hoarding bug's "Setting target object and going towards it." line. Warnings, errors and other mods' lines are never touched.
- Two settings, both on by default and live (no restart): `MutePuma` and `MuteHoarderBug`. LethalConfig support.

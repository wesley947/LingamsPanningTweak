# Lingam's Panning Tweak v1.2.0 RC3 — Frustration voices (sound only)

**Experimental RC3 for Vintage Story game 1.23.0-pre.2 only.**

## What's new
- Uses **the actual built-in Seraph voice system**, `EntityTalkUtil.Talk(EnumTalkType)`, not the client `.debug talk` command or pre-recorded static audio files.
- On the **third consecutive completed pan with no reward**: `Smallhurt`.
- On the **fourth**: `Hurt`.
- On the **fifth**: `Hurt2`.
- On 1, 2, and 6+ empty pans: no additional frustration voice; the voices don't repeat indefinitely.
- Any actual reward **resets the empty streak**, whether it enters inventory or drops in water.
- Voice is **server-broadcast** as a normal Seraph voice packet, to be heard by clients close enough to the panner (vanilla voice playback distance); each player's streak is independent.
- **No animation**, hotbar switching, damage, fatigue, or changes to panning mechanics.
- Per-player preference: `/panning frustration on|off` (RC3 defaults ON).
- This preference is separate from `/panning sounds on|off`. All existing RC2 sounds, including the medium sploosh at 1.25×, remain unchanged.

## RC3 quick voice auditions (no waiting for random pans)
With RC3 installed, these server commands play real Seraph voice reactions directly, even with the pan in hand:
- `/panning frustration smallhurt`
- `/panning frustration hurt`
- `/panning frustration hurt2`

These test-only commands do not alter the streak. Voice transmission uses the same API path as automatic reactions. They are not related to the .debug command.

## Real empty-pan test
1. Fully exit Vintage Story before installing RC3: replacing the DLL while the game is still running can cause an "assembly already loaded" error.
2. Remove older Panning Tweak RC ZIPs from the 1.23 Pre2 Mods folder and install `lingamspanningtweak_1.2.0-rc.3_vs1.23.0-pre.2.zip` **alone**. Confirm Mod Manager shows `1.2.0-rc.3`.
3. Use `/panning frustration on`. Pan continuously. Listen for `Smallhurt`, `Hurt`, `Hurt2` after 3, 4, 5 no-reward pans in a row.
4. If a reward occurs before three failures, the streak starts over. A full-inventory **sploosh also resets** the streak.
5. If testing multiplayer, stand near another player, pan, and see whether the other player hears your Seraph.
6. Test `/panning frustration off`; no frustration voice should play, but normal reward and splash sounds remain.

## Diagnostics
Server log prints `[Panning Tweak RC3] Empty pans: N, server voice: Smallhurt/Hurt/Hurt2` only when an automatic voice cue is requested.
A successful compile confirms API compatibility, not audible in-game results.

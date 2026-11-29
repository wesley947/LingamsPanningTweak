# Lingam's Panning Tweak v1.2.0-rc.1 — Audible Rewards RC1 (Vintage Story 1.23.0-pre.2)

**RC1 is a new experimental test release, not a replacement for published v1.1.x.**
The RC number is explicit in the ZIP filename, mod manager version, GitHub tag, and release title.

## Fix for missing sploosh
- Earlier v1.2.0-pre.3 inspected water only at the panning player's **rounded block position**. This can be a non-water block even when the player's feet are in water, unexpectedly suppressing the splash.
- RC1 plays **vanilla `game:sounds/environment/smallsplash`** whenever vanilla rejects a panning reward from the inventory; since normal panning requires water, that is the correct cue. No per-item inventory-placement sound is played on a rejected reward.
- Normal collected rewards still play **the item's current vanilla `InvPlace` sound**. No reward means no new cue.
- The game continues doing all loot rolls and spawning: no changes to odds, items, inventory, movement, or drop physics.
- `/panning sounds on|off` remains default-on and persistent.
- Temporary RC1 diagnostic in the server/game log when a reward fails to enter the inventory: `[Panning Tweak RC1] Reward rejected by inventory; vanilla sploosh triggered.` This records the code path, not necessarily that speakers produced an audible sound.

## Test
1. Remove older Panning Tweak ZIPs from the **Vintage Story 1.23.0-pre.2 data Mods folder**; keep one RC1 ZIP only. Check mod manager displays **1.2.0-rc.1**.
2. With inventory space, pan until you obtain a reward: hear its familiar item-placement sound.
3. With a full inventory while panning in water, wait for an item to drop: hear **only a sploosh**, with no inventory item sound. Confirm a reward is on the ground.
4. If a reward visibly drops but no splash is audible, inspect the game log for `[Panning Tweak RC1]`, which will distinguish an inventory detection issue from a playback issue.
5. Verify `/panning sounds on` is enabled; `/panning sounds off` disables added cues.

Built against Vintage Story 1.23.0-pre.2 official server assemblies. In-game RC1 feedback needed before public ModDB release. Earlier versions remain available for rollback.

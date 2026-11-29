# Lingam's Panning Tweak v1.2.0-pre.3 — Splash-only dropped rewards

**Experimental mod prerelease for Vintage Story game v1.23.0-pre.2.**

## Change since v1.2.0-pre.2
- **Collected reward:** Play the actual item's vanilla 1.23 inventory-placement sound, looked up at reward time.
- **Inventory rejects reward into water:** Play **only** the vanilla `smallsplash` sound, with random pitch variation. Do **not** play the item's inventory-placement sound.
- **Dropped reward on dry land:** No additional sound from this feature. (Panning normally takes place in water.)
- **No reward:** No added sound.
- This makes a splash mean *"Oops! What did I drop?"* — look down for the dropped item.

## Preserved
- Original loot chances, quantities, physics, and inventory behavior are unchanged.
- Top-of-stack and overhead panning, tooltips, and Wading Stability remain as before.
- The `/panning sounds on|off` preference (default on, persistent) controls both reward and splash sounds.
- No custom audio or per-item sound mapping. Uses only vanilla Vintage Story assets.

## Quick test
1. Remove v1.2.0-pre.2 ZIP from the Pre2 Mods directory and install **only** v1.2.0-pre.3.
2. With inventory space, pan until a reward arrives: hear its placement sound, no splash.
3. With full inventory while standing in water, pan until a reward falls: hear the **sploosh only**, not its item sound. Confirm reward on the ground.
4. Optional: toggle `/panning sounds off` and confirm both added cues stop.

**Build verification and actual in-game splash feedback are separate checks. Prior GitHub prereleases remain unchanged.**

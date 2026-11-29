# Lingam's Panning Tweak v1.2.0 RC2 — Louder dropped-reward splash

**Test release exclusively for Vintage Story 1.23.0-pre.2.**

## RC2 vs RC1
- When a panning reward is rejected because inventory is full, use the game's **medium splash** (`game:sounds/environment/mediumsplash`) instead of the small splash.
- Play at **1.25× the normal volume multiplier**, with randomized pitch. This is a larger splash sound and a slightly stronger volume setting, because RC1's small splash at 1.0× was barely audible in gameplay.
- A rejected reward still plays **only the sploosh**; no item-placement sound that might reveal the item.
- A collected reward still plays **only its dynamically looked-up vanilla inventory-placement sound**.
- No reward: no added sound.
- The original loot, item drop, and inventory logic remain unchanged. Wading Stability and overhead panning unchanged.
- `/panning sounds on|off` controls the audio, default ON, persistent.
- RC2 diagnostic in server log: `[Panning Tweak RC2] Reward rejected by inventory; vanilla medium sploosh requested (1.25x).`

## Test
1. **Fully close Vintage Story before changing the ZIP** to prevent the runtime retaining a previous version of LingamsPanningTweak.dll.
2. Remove older test ZIP from the Pre2 Mods folder; install `lingamspanningtweak_1.2.0-rc.2_vs1.23.0-pre.2.zip` alone.
3. Confirm the Mod Manager displays **1.2.0-rc.2**.
4. With full inventory, pan standing in water; reward should drop and a clearly audible medium **sploosh** should play, with no item-placement audio.
5. Pan with spare inventory space and check that the item sound still plays on collected rewards.
6. If volume is still low, report back. We can compare larger vanilla sounds without touching reward mechanics.

**Verified build against official Vintage Story Pre2 assemblies; in-game sound volume requires testing.**

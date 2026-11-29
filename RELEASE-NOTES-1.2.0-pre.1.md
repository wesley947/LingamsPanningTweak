# Lingam's Panning Tweak v1.2.0-pre.1 — Audible Panning Rewards
**For Vintage Story 1.23.0-pre.2 ONLY. Experimental build for in-game testing.**
This version adds sound feedback for panning loot while keeping existing panning and Wading Stability behavior unchanged.

## Audible Panning Rewards
- When a reward enters your inventory, hear that **actual item's vanilla inventory-placement sound**.
- When your inventory rejects the reward and the game drops it, hear the **same item's sound 50% louder**.
- When a pan produces no loot, there is **no added sound**.
- Sounds are looked up fresh from the reward's `GetHeldSounds(...).InvPlace` each time; no per-item mapping, no custom sound assets.
- Sound is played for the **panning player only**.
- New command: `/panning sounds on|off` (default **on**), or `/panning sounds` to check status. Your preference persists.
- Water-drop behavior still uses the **vanilla dropped-item physics and effects**. A separate splash cue has not been added: we have not verified the exact vanilla sound asset or whether the engine already plays a splash, and do not want to introduce an incorrect or duplicate sound.

## Unchanged
- Original overhead-block and top-down panning, tooltips, and vanilla loot tables.
- Wading Stability, `/panning drift on|off`, and saved drift preferences.
- No reward probabilities or item quantities modified.

## Test plan
1. Back up your Pre2 world or use a disposable world; replace the old ZIP (do not run two mod versions).
2. Pan until a reward enters your inventory: listen for the actual item's placement sound.
3. Pan with a full inventory: verify the item drops normally and its placement sound is louder.
4. Pan without a reward: confirm no added sound.
5. Verify `/panning sounds off` silences added sounds; `on` restores them; restart to verify persistence.
6. Verify original panning and Wading Stability still work.
7. Optional: listen for vanilla water splash when a dropped item enters the water, and report if you hear one.

**This is a new Pre2 experimental version; in-game audio behavior has not yet been verified.**
The published v1.1.x releases remain available and unchanged.

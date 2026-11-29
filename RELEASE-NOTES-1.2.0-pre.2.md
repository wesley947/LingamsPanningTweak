# Lingam's Panning Tweak v1.2.0-pre.2 — Water-drop sploosh
**Experimental release for Vintage Story 1.23.0-pre.2 only.**

## Changes since v1.2.0-pre.1
- When panning generates a reward but the player's inventory **rejects** it, the original game continues spawning it at the player's feet as before.
- If the feet are in **water**, play Vintage Story's own `game:sounds/environment/smallsplash` sound, with the engine's normal randomized pitch. This is the same built-in splash asset used by vanilla water effects. No new files.
- The existing louder **item-specific inventory placement sound** still plays when an item drops.
- When the item successfully enters inventory, there is **no splash sound**.
- When no reward occurs, there is **no additional sound**.
- `/panning sounds off` disables both the item sound and this extra splash.
- Other liquids such as lava and drops on dry ground do not trigger this water splash.
- No loot, quantity, inventory, spawning, or movement mechanics changed.

## Why this is needed
Vintage Story's passive physics calls `OnCollideWithLiquid` for an item crossing into water. But `BlockPan.CreateDrop` spawns a rejected reward at the panning player's position, often **already inside water**, so the water-entry event may not occur. We emit one small vanilla splash for that specific case. Native water physics is left untouched.

## In-game tests
1. **Remove** any older Panning Tweak ZIP from the 1.23 Pre2 Mods folder, then install only this ZIP.
2. Pan with inventory space: hear item-specific placement sound; **no splash**.
3. Pan with deliberately full inventory while standing in water: hear louder item sound **and** small sploosh; reward still appears as a dropped item.
4. Use `/panning sounds off`; confirm both added sounds stop. Use `/panning sounds on` to restore them.
5. Confirm Wading Stability, top-of-stack panning, and original rewards still work.

Note: Vanilla chooses small/medium/large splash sounds according to an entity's splash strength; this deliberately uses the small-item asset with randomized pitch, not arbitrarily loud medium/large splashes.

**Compiled against official 1.23.0-pre.2 assemblies; in-game behavior of the new splash cue still needs confirmation.** Previous v1.2.0-pre.1 and v1.1.x releases remain unchanged.

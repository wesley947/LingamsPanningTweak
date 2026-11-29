using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;

namespace PanningMod;

/// <summary>
/// Changes only the one inventory-give CALL inside vanilla BlockPan.CreateDrop.
/// The vanilla reward selection, odds, inventory transfer and entity drop remain
/// completely unchanged. No custom sound assets or fixed item-to-sound table.
/// </summary>
[HarmonyPatch(typeof(BlockPan), "CreateDrop")]
internal static class AudiblePanningRewardsPatch
{
    private static readonly MethodInfo TryGive = AccessTools.Method(
        typeof(IPlayerInventoryManager), nameof(IPlayerInventoryManager.TryGiveItemstack),
        new[] { typeof(ItemStack), typeof(bool) });

    private static readonly MethodInfo GiveWithAudio = AccessTools.Method(
        typeof(AudiblePanningRewardsPatch), nameof(GiveItemWithAudio));

    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        // If a future game version changes the reward path, leave vanilla
        // unchanged instead of risking a malformed patch or altering loot.
        var matches = code.Where(instruction => instruction.Calls(TryGive)).ToList();
        if (matches.Count != 1)
            return code;

        var modified = new List<CodeInstruction>(code.Count + 1);
        foreach (var instruction in code)
        {
            if (!ReferenceEquals(instruction, matches[0]))
            {
                modified.Add(instruction);
                continue;
            }

            // Vanilla stack at this call: inventory manager, item stack, notify flag.
            // Add the CreateDrop(byEntity, ...) argument then call the wrapper.
            // The wrapper returns the original bool, preserving vanilla's
            // branching to SpawnItemEntity when the inventory cannot take it.
            var loadPlayer = new CodeInstruction(OpCodes.Ldarg_1);
            loadPlayer.labels.AddRange(instruction.labels);
            instruction.labels.Clear();
            loadPlayer.blocks.AddRange(instruction.blocks);
            instruction.blocks.Clear();
            modified.Add(loadPlayer);
            instruction.opcode = OpCodes.Call;
            instruction.operand = GiveWithAudio;
            modified.Add(instruction);
        }
        return modified;
    }

    private static bool GiveItemWithAudio(
        IPlayerInventoryManager inventory,
        ItemStack reward,
        bool slotNotifyEffect,
        EntityAgent byEntity)
    {
        // Read the sound from the actual reward on EVERY successful loot roll.
        // This lets subsequent 1.23 updates and modded items supply new sounds.
        SoundAttributes? placement = null;
        IPlayer listener = null;
        try
        {
            if (byEntity is EntityPlayer player &&
                player.WatchedAttributes.GetBool(PanningModSystem.SoundsAttributeKey, true))
            {
                listener = player.Player;
                var sounds = reward?.Collectible?.GetHeldSounds(reward, null);
                if (sounds != null && sounds.InvPlace.Location != null)
                    placement = sounds.InvPlace;
            }
        }
        catch (Exception ex)
        {
            byEntity?.World?.Logger?.Warning("[Panning Tweak] Reward sound lookup: " + ex.Message);
        }

        // CRITICAL: exactly the same vanilla inventory method, exactly once.
        // Do not clone/alter the actual reward, modify loot probabilities,
        // or interfere with the subsequent vanilla dropped-item behavior.
        bool collected = inventory.TryGiveItemstack(reward, slotNotifyEffect);

        // Play the item's real inventory-place sound ONLY if it entered
        // the inventory. A dropped reward should be a surprise; the splash
        // is the sole extra alert when it lands in water.
        // Missing/undefined item sounds remain silent. Server-side
        // PlaySoundFor targets the panner, not everyone nearby.
        if (collected && listener != null && placement.HasValue)
        {
            try
            {
                byEntity.World.PlaySoundFor(placement.Value, listener, 0.65f);
            }
            catch (Exception ex)
            {
                byEntity.World.Logger.Warning("[Panning Tweak] Reward sound playback: " + ex.Message);
            }
        }
        // Vanilla water-entry splashes fire when an item crosses into water.
        // Panning instead spawns a rejected reward at the player's feet,
        // which are already in water; that transition can be missed.
        // Reuse the same smallsplash asset as vanilla and let the audio
        // engine randomize its pitch. Never play on successful collection.
        if (!collected && listener != null)
        {
            try
            {
                var fluid = byEntity.World.BlockAccessor.GetBlock(
                    byEntity.Pos.AsBlockPos, BlockLayersAccess.Fluid);
                if (fluid != null && string.Equals(fluid.LiquidCode, "water", StringComparison.OrdinalIgnoreCase))
                {
                    byEntity.World.PlaySoundFor(
                        new AssetLocation("sounds/environment/smallsplash"),
                        listener, randomizePitch: true, range: 24f, volume: 0.85f);
                }
            }
            catch (Exception ex)
            {
                byEntity.World.Logger.Warning("[Panning Tweak] Water reward splash: " + ex.Message);
            }
        }

        return collected;
    }
}

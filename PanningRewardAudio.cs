using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Util;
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

    // A separate streak for each player's entity, automatically discarded when
    // that entity unloads. No inventory items, save data, or loot odds changed.
    private sealed class PanningStreak
    {
        public bool ProducedReward;
        public int EmptyPans;
    }

    private static readonly ConditionalWeakTable<EntityPlayer, PanningStreak> Streaks = new();

    private static PanningStreak GetStreak(EntityPlayer player) =>
        Streaks.GetValue(player, _ => new PanningStreak());

    internal static void ClearStreak(EntityPlayer player)
    {
        if (player != null && Streaks.TryGetValue(player, out var streak))
        {
            streak.ProducedReward = false;
            streak.EmptyPans = 0;
        }
    }

    // CreateDrop is invoked by vanilla once for each fully completed pan
    // (server side). The existing TryGive wrapper marks the result as reward.
    // Postfix then distinguishes a genuinely empty roll from an item dropped
    // because the inventory was full.
    [HarmonyPrefix]
    private static void BeforeCreateDrop(EntityAgent byEntity)
    {
        if (byEntity is EntityPlayer player && byEntity.World.Side == EnumAppSide.Server)
            GetStreak(player).ProducedReward = false;
    }

    [HarmonyPostfix]
    private static void AfterCreateDrop(EntityAgent byEntity)
    {
        if (byEntity is not EntityPlayer player || byEntity.World.Side != EnumAppSide.Server)
            return;

        var streak = GetStreak(player);
        if (streak.ProducedReward)
        {
            streak.EmptyPans = 0;
            return;
        }

        // This experimental voice feature is independent of reward sounds.
        // Default ON for RC3, but each player may opt out persistently.
        if (!player.WatchedAttributes.GetBool(PanningModSystem.FrustrationAttributeKey, true))
        {
            streak.EmptyPans = 0;
            return;
        }

        if (streak.EmptyPans < 6) streak.EmptyPans++;
        EnumTalkType? reaction = streak.EmptyPans switch
        {
            3 => EnumTalkType.Smallhurt,
            4 => EnumTalkType.Hurt,
            5 => EnumTalkType.Hurt2,
            _ => null
        };

        if (!reaction.HasValue) return;

        try
        {
            // Actual Seraph voice utility: on the server, Talk broadcasts its
            // standard voice packet, which clients play using that Seraph's
            // own voice. No .debug command, damage, or animation is invoked.
            player.talkUtil?.Talk(reaction.Value);
            byEntity.World.Logger.Notification(
                "[Panning Tweak RC3] Empty pans: " + streak.EmptyPans
                + ", server voice: " + reaction.Value);
        }
        catch (Exception ex)
        {
            byEntity.World.Logger.Warning("[Panning Tweak RC3] Frustration voice: " + ex.Message);
        }
    }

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

        // Count this as a reward even if a full inventory makes vanilla drop
        // the item into the water. Mark BEFORE the original transfer call.
        if (byEntity is EntityPlayer panner && byEntity.World.Side == EnumAppSide.Server)
            GetStreak(panner).ProducedReward = true;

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
        // Vanilla drops the rejected item at the panning player's feet.
        // Panning requires standing in water, but the player's rounded block
        // position may resolve to a non-fluid block even while feet are wet.
        // In pre.3, testing fluid at Pos.AsBlockPos could silently skip the
        // splash. RC1 follows vanilla's actual rejected-inventory branch
        // instead of guessing which block contains the player's feet.
        // RC2 uses vanilla mediumsplash with randomized pitch at 1.25x volume.
        // RC1 smallsplash at 1.0x was too quiet in normal in-game tests.
        // Never play any item-placement sound for a rejected reward.
        if (!collected && listener != null)
        {
            try
            {
                byEntity.World.PlaySoundFor(
                    new AssetLocation("sounds/environment/mediumsplash"),
                    listener, randomizePitch: true, range: 24f, volume: 1.25f);

                // Temporary test-only diagnostic: confirms the audio branch
                // was reached without touching the original reward item.
                byEntity.World.Logger.Notification(
                    "[Panning Tweak RC3] Reward rejected by inventory; vanilla medium sploosh requested (1.25x).");
            }
            catch (Exception ex)
            {
                byEntity.World.Logger.Warning("[Panning Tweak RC3] Water reward splash: " + ex.Message);
            }
        }

        return collected;
    }
}

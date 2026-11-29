using System;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using Vintagestory.API.MathTools;
using Vintagestory.API.Util;
using Vintagestory.GameContent;

namespace PanningMod;

public class PanningModSystem : ModSystem
{
    private const string PatchId = "lingamspanningtweak";
    private static readonly object PatchLock = new();
    private static Harmony sharedHarmony;
    private static int activeInstances;
    private bool started;

    public override void Start(ICoreAPI api)
    {
        lock (PatchLock)
        {
            if (started) return;

            if (activeInstances == 0)
            {
                var harmony = new Harmony(PatchId);
                harmony.PatchAll(typeof(PanningModSystem).Assembly);
                sharedHarmony = harmony;
            }

            activeInstances++;
            started = true;
        }
    }

    internal const string DriftAttributeKey = "lingamspanningtweakWaterDriftOn";
    internal const string SoundsAttributeKey = "lingamspanningtweakRewardSoundsOn";
    internal const string FrustrationAttributeKey = "lingamspanningtweakFrustrationOn";

    public override void StartServerSide(ICoreServerAPI api)
    {
        // /panning is a server command; each player's preference is saved and
        // synchronized via WatchedAttributes to client-side player physics.
        api.ChatCommands.Create("panning")
            .WithDescription("Lingam's Panning Tweak: drift, reward sounds, frustration voices")
            .RequiresPrivilege(Privilege.chat)
            .RequiresPlayer()
            .WithArgs(
                api.ChatCommands.Parsers.OptionalWord("feature"),
                api.ChatCommands.Parsers.OptionalWord("setting"))
            .HandleWith(args =>
            {
                if (args.Caller.Player?.Entity == null)
                    return TextCommandResult.Error("This command is available to players only.");

                string feature = args[0] as string;
                string setting = args[1] as string;

                bool isDrift = string.Equals(feature, "drift", StringComparison.OrdinalIgnoreCase);
                bool isSounds = string.Equals(feature, "sounds", StringComparison.OrdinalIgnoreCase);
                bool isFrustration = string.Equals(feature, "frustration", StringComparison.OrdinalIgnoreCase);
                if (!isDrift && !isSounds && !isFrustration)
                    return TextCommandResult.Success(
                        "Usage: /panning drift [on|off], /panning sounds [on|off], "
                        + "or /panning frustration [on|off|smallhurt|hurt|hurt2] (RC3 voice test)");

                var attributes = args.Caller.Player.Entity.WatchedAttributes;

                if (isFrustration)
                {
                    bool enabled = attributes.GetBool(FrustrationAttributeKey, true);
                    if (string.IsNullOrEmpty(setting))
                        return TextCommandResult.Success(
                            "Panning frustration voices are " + (enabled ? "ON." : "OFF.")
                            + " Test sounds with /panning frustration smallhurt|hurt|hurt2.");

                    // RC3-only manual audition command: sends the exact same
                    // server voice event as an actual empty-pan streak.
                    EnumTalkType? testVoice = setting.ToLowerInvariant() switch
                    {
                        "smallhurt" => EnumTalkType.Smallhurt,
                        "hurt" => EnumTalkType.Hurt,
                        "hurt2" => EnumTalkType.Hurt2,
                        _ => null
                    };
                    if (testVoice.HasValue)
                    {
                        if (args.Caller.Player.Entity is not EntityPlayer panner
                            || panner.talkUtil == null)
                            return TextCommandResult.Error("Seraph voice isn't ready yet.");

                        try
                        {
                            panner.talkUtil.Talk(testVoice.Value);
                            return TextCommandResult.Success(
                                "RC3 voice test: " + testVoice.Value
                                + " (normal server broadcast; no emote animation).");
                        }
                        catch (Exception ex)
                        {
                            return TextCommandResult.Error(
                                "RC3 voice test failed: " + ex.Message);
                        }
                    }

                    if (string.Equals(setting, "on", StringComparison.OrdinalIgnoreCase))
                        enabled = true;
                    else if (string.Equals(setting, "off", StringComparison.OrdinalIgnoreCase))
                        enabled = false;
                    else
                        return TextCommandResult.Error(
                            "Usage: /panning frustration [on|off|smallhurt|hurt|hurt2]");

                    attributes.SetBool(FrustrationAttributeKey, enabled);
                    attributes.MarkPathDirty(FrustrationAttributeKey);
                    return TextCommandResult.Success(
                        "Panning frustration voices " + (enabled ? "ON." : "OFF."));
                }
                if (isSounds)
                {
                    bool soundsOn = attributes.GetBool(SoundsAttributeKey, true);
                    if (string.IsNullOrEmpty(setting))
                        return TextCommandResult.Success("Audible Panning Rewards are " + (soundsOn ? "ON." : "OFF."));

                    if (string.Equals(setting, "on", StringComparison.OrdinalIgnoreCase))
                        soundsOn = true;
                    else if (string.Equals(setting, "off", StringComparison.OrdinalIgnoreCase))
                        soundsOn = false;
                    else
                        return TextCommandResult.Error("Usage: /panning sounds [on|off]");

                    attributes.SetBool(SoundsAttributeKey, soundsOn);
                    attributes.MarkPathDirty(SoundsAttributeKey);
                    return TextCommandResult.Success("Audible Panning Rewards " + (soundsOn ? "ON." : "OFF."));
                }

                bool driftOn = attributes.GetBool(DriftAttributeKey, false);

                if (string.IsNullOrEmpty(setting))
                    return TextCommandResult.Success(driftOn
                        ? "Water drift is ON (vanilla behavior)."
                        : "Water drift is OFF while wading on solid ground (Wading Stability active).");

                if (string.Equals(setting, "on", StringComparison.OrdinalIgnoreCase))
                    driftOn = true;
                else if (string.Equals(setting, "off", StringComparison.OrdinalIgnoreCase))
                    driftOn = false;
                else
                    return TextCommandResult.Error("Usage: /panning drift [on|off]");

                attributes.SetBool(DriftAttributeKey, driftOn);
                attributes.MarkPathDirty(DriftAttributeKey);

                return TextCommandResult.Success(driftOn
                    ? "Water drift ON: vanilla currents restored."
                    : "Water drift OFF: Wading Stability active. Swimming and submerged currents remain unchanged.");
            });

        // Only consecutive empty pans while a pan remains in the active hand
        // count toward frustration voices. Moving or dropping it clears the run.
        api.Event.RegisterGameTickListener(_ =>
        {
            foreach (var onlinePlayer in api.World.AllOnlinePlayers)
            {
                if (onlinePlayer.Entity is EntityPlayer player &&
                    player.Player?.InventoryManager?.ActiveHotbarSlot?.Itemstack?.Collectible is not BlockPan)
                {
                    AudiblePanningRewardsPatch.ClearStreak(player);
                }
            }
        }, 250);
    }

    public override void Dispose()
    {
        lock (PatchLock)
        {
            if (!started) return;

            started = false;
            activeInstances--;

            if (activeInstances == 0)
            {
                sharedHarmony?.UnpatchAll(PatchId);
                sharedHarmony = null;
            }
        }
    }
}

[HarmonyPatch(typeof(BlockPan), "TryTakeMaterial")]
internal static class PanMaterialPatch
{
    [HarmonyPrefix]
    private static bool Prefix(
        BlockPan __instance,
        ItemSlot slot,
        EntityAgent byEntity,
        BlockPos position)
    {
        var world = byEntity.World;
        var blocks = world.BlockAccessor;

        if (!__instance.IsPannableMaterial(blocks.GetBlock(position)))
            return true;

        // Find the highest block in this continuous pannable column.
        var top = position.Copy();

        while (top.Y + 1 < blocks.MapSizeY &&
               __instance.IsPannableMaterial(blocks.GetBlock(top.UpCopy())))
        {
            top.Up();
        }

        // Respect permissions at the block we actually consume.
        var player = (byEntity as EntityPlayer)?.Player;
        if (player == null ||
            !world.Claims.TryAccess(
                player, top, EnumBlockAccessFlags.BuildOrBreak))
            return false;

        var block = blocks.GetBlock(top);
        string layer = block.Variant["layer"];

        if (layer != null)
        {
            // Preserve vanilla's original material identification.
            string baseCode =
                block.FirstCodePart() + "-" + block.FirstCodePart(1);

            var original = world.GetBlock(new AssetLocation(block.Code.Domain, baseCode));
            if (original == null) return false;

            int nextId = 0;

            if (layer != "1")
            {
                if (!int.TryParse(layer, out int level) || level <= 1)
                    return false;

                var next = world.GetBlock(
                    block.CodeWithVariant("layer", (level - 1).ToString()));

                if (next == null) return false;
                nextId = next.BlockId;
            }

            __instance.SetMaterial(slot, original);
            blocks.SetBlock(nextId, top);
        }
        else
        {
            // Preserve vanilla's custom pannedBlock behavior.
            string pannedCode = block.Attributes["pannedBlock"].AsString();

            var next = pannedCode != null
                ? world.GetBlock(AssetLocation.Create(
                    pannedCode, block.Code.Domain))
                : world.GetBlock(block.CodeWithVariant("layer", "7"));

            if (next == null)
            {
                world.Logger.Warning(
                    "Missing panned block for " + block.Code);
                return false;
            }

            __instance.SetMaterial(slot, block);
            blocks.SetBlock(next.BlockId, top);
        }

        blocks.TriggerNeighbourBlockUpdate(top);
        slot.MarkDirty();

        // Skip only vanilla's material-collection method.
        return false;
    }
}

[HarmonyPatch(typeof(Block), nameof(Block.GetPlacedBlockInfo))]
internal static class PanningBlockInfoPatch
{
    [HarmonyPostfix]
    private static void Postfix(
        Block __instance,
        IWorldAccessor world,
        BlockPos pos,
        IPlayer forPlayer,
        ref string __result)
    {
        var slot = forPlayer?.InventoryManager?.ActiveHotbarSlot;

        if (slot?.Itemstack?.Collectible is not BlockPan pan)
            return;

        // Only show when the pan is empty.
        if (pan.GetBlockMaterialCode(slot.Itemstack) != null)
            return;

        var blocks = world.BlockAccessor;
        if (!pan.IsPannableMaterial(blocks.GetBlock(pos)))
            return;

        // Find the highest connected pannable block.
        var top = pos.Copy();

        while (top.Y + 1 < blocks.MapSizeY &&
               pan.IsPannableMaterial(blocks.GetBlock(top.UpCopy())))
        {
            top.Up();
        }

        // Nothing to explain for ordinary single-block panning.
        if (top.Y == pos.Y)
            return;

        // Use Vintage Story's actual localized block name.
        var topBlock = blocks.GetBlock(top);
        string materialName = topBlock.GetPlacedBlockName(world, top);

        if (string.IsNullOrWhiteSpace(materialName))
            return;

        string message = "Will pan " + materialName + " from the top";

        __result = string.IsNullOrWhiteSpace(__result)
            ? message
            : __result.TrimEnd() + "\n" + message;
    }
}
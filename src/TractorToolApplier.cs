using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using StardewValley.Tools;
using SObject = StardewValley.Object;

namespace GameHub.Stardew.TractorMod;

/// <summary>
/// Applies the farmer's currently equipped Stardew Valley 1.6 tool or consumable (seeds/fertilizer)
/// across a configurable tile radius around the player.
/// </summary>
internal static class TractorToolApplier
{
    private const string ArtifactSpotQid = "(O)590";
    private const string SeedSpotQid = "(O)SeedSpot";

    /// <summary>
    /// Apply the player's currently equipped tool or item across all tiles within <paramref name="distance"/>.
    /// Returns true if at least one tile action was performed.
    /// </summary>
    public static bool ApplyEquippedInRadius(GameLocation location, Farmer player, TractorConfig config)
    {
        int distance = Math.Clamp(config.Distance, 0, 15);
        Point origin = player.TilePoint;

        Tool? currentTool = player.CurrentTool;
        SObject? activeObject = player.ActiveObject;

        if (currentTool == null && activeObject == null)
            return false;

        // Preserve player stamina during automated tractor sweeps so high-radius sweeps cannot exhaust the farmer.
        float savedStamina = player.Stamina;
        bool didWork = false;

        try
        {
            if (currentTool is WateringCan can && config.InfiniteWateringCan && can.WaterLeft < can.waterCanMax)
                can.WaterLeft = can.waterCanMax;

            for (int dx = -distance; dx <= distance; dx++)
            {
                for (int dy = -distance; dy <= distance; dy++)
                {
                    Vector2 tile = new(origin.X + dx, origin.Y + dy);
                    if (!location.isTileOnMap(tile))
                        continue;

                    if (currentTool != null)
                    {
                        didWork |= ApplyToolToTile(location, player, currentTool, tile, config);
                    }
                    else if (activeObject != null)
                    {
                        if (activeObject.Stack <= 0 || !ReferenceEquals(player.ActiveObject, activeObject))
                            return didWork;

                        didWork |= ApplyHeldObjectToTile(location, player, activeObject, tile, config);
                    }
                }
            }
        }
        finally
        {
            if (player.Stamina < savedStamina)
                player.Stamina = savedStamina;
        }

        return didWork;
    }

    private static bool ApplyToolToTile(GameLocation location, Farmer player, Tool tool, Vector2 tile, TractorConfig config)
    {
        return tool switch
        {
            Hoe hoe => ApplyHoe(location, player, hoe, tile, config),
            WateringCan can => ApplyWateringCan(location, player, can, tile, config),
            Pickaxe pickaxe => ApplyPickaxe(location, player, pickaxe, tile, config),
            Axe axe => ApplyAxe(location, player, axe, tile, config),
            MeleeWeapon weapon => ApplyWeaponOrScythe(location, player, weapon, tile, config),
            _ => false
        };
    }

    private static bool ApplyHoe(GameLocation location, Farmer player, Hoe hoe, Vector2 tile, TractorConfig config)
    {
        if (!config.TillDirtAndDigSpots)
            return false;

        int tileX = (int)tile.X;
        int tileY = (int)tile.Y;
        int pixelX = tileX * Game1.tileSize + Game1.tileSize / 2;
        int pixelY = tileY * Game1.tileSize + Game1.tileSize / 2;

        // 1. Dig artifact spots and 1.6 wild seed spots.
        if (location.objects.TryGetValue(tile, out SObject? obj))
        {
            if (obj.QualifiedItemId == ArtifactSpotQid || obj.QualifiedItemId == SeedSpotQid)
            {
                hoe.DoFunction(location, pixelX, pixelY, 1, player);
                return true;
            }
            return false;
        }

        // 2. Dig forage crops (e.g., Island Ginger) already growing in HoeDirt.
        if (location.terrainFeatures.TryGetValue(tile, out TerrainFeature? tf))
        {
            if (tf is HoeDirt dirt && dirt.crop != null && dirt.crop.forageCrop.Value)
            {
                return dirt.performToolAction(hoe, 0, tile);
            }
            return false;
        }

        // 3. Till diggable bare dirt tiles (skipping tiles blocked by buildings, clumps, bushes, or water).
        if (IsOccupiedByResourceClump(location, tileX, tileY) || IsOccupiedByLargeTerrainFeature(location, tileX, tileY))
            return false;

        if (location.doesTileHaveProperty(tileX, tileY, "Diggable", "Back") == null)
            return false;

        if (location.IsTileBlockedBy(tile, CollisionMask.All, CollisionMask.Farmers | CollisionMask.Characters))
            return false;

        hoe.DoFunction(location, pixelX, pixelY, 1, player);
        return location.terrainFeatures.ContainsKey(tile);
    }

    private static bool ApplyWateringCan(GameLocation location, Farmer player, WateringCan can, Vector2 tile, TractorConfig config)
    {
        int tileX = (int)tile.X;
        int tileY = (int)tile.Y;

        if (config.InfiniteWateringCan)
        {
            can.WaterLeft = can.waterCanMax;
        }
        else if (can.WaterLeft < can.waterCanMax && location.CanRefillWateringCanOnTile(tileX, tileY))
        {
            can.WaterLeft = can.waterCanMax;
        }

        if (can.WaterLeft <= 0 && !can.IsBottomless)
            return false;

        // Water regular HoeDirt.
        if (location.terrainFeatures.TryGetValue(tile, out TerrainFeature? tf) && tf is HoeDirt dirt)
        {
            if (dirt.needsWatering() && !dirt.isWatered())
            {
                dirt.performToolAction(can, 0, tile);
                if (!dirt.isWatered())
                    dirt.state.Value = HoeDirt.watered;

                ConsumeWaterIfNeeded(can, config);
                return true;
            }
            return false;
        }

        // Water IndoorPot dirt.
        if (location.objects.TryGetValue(tile, out SObject? obj) && obj is IndoorPot pot && pot.hoeDirt.Value is { } potDirt)
        {
            if (potDirt.needsWatering() && !potDirt.isWatered())
            {
                pot.performToolAction(can);
                if (!potDirt.isWatered())
                    potDirt.state.Value = HoeDirt.watered;

                ConsumeWaterIfNeeded(can, config);
                return true;
            }
        }

        return false;
    }

    private static void ConsumeWaterIfNeeded(WateringCan can, TractorConfig config)
    {
        if (!config.InfiniteWateringCan && !can.IsBottomless && can.WaterLeft > 0)
            can.WaterLeft--;
    }

    private static bool ApplyPickaxe(GameLocation location, Farmer player, Pickaxe pickaxe, Vector2 tile, TractorConfig config)
    {
        int tileX = (int)tile.X;
        int tileY = (int)tile.Y;
        int pixelX = tileX * Game1.tileSize + Game1.tileSize / 2;
        int pixelY = tileY * Game1.tileSize + Game1.tileSize / 2;
        bool didWork = false;

        // 1. Break stones and weeds (never break player machines, chests, sprinklers, or scarecrows).
        if (config.ClearDebris && location.objects.TryGetValue(tile, out SObject? obj) && !IsProtectedPlayerObject(obj))
        {
            if (obj.IsBreakableStone())
            {
                pickaxe.DoFunction(location, pixelX, pixelY, 1, player);
                return true;
            }
            if (obj.IsWeeds())
            {
                obj.cutWeed(player);
                location.Objects.Remove(tile);
                return true;
            }
        }

        // 2. Break boulder / mine rock / meteorite ResourceClumps.
        if (config.ClearResourceClumps)
        {
            ResourceClump? clump = FindResourceClumpAt(location, tileX, tileY);
            if (clump != null && IsPickaxeResourceClump(clump))
            {
                if (clump.performToolAction(pickaxe, 1, tile))
                    location.resourceClumps.Remove(clump);
                return true;
            }
        }

        // 3. Clear dead crops or un-till empty HoeDirt.
        if (location.terrainFeatures.TryGetValue(tile, out TerrainFeature? tf) && tf is HoeDirt dirt)
        {
            if (dirt.crop != null && dirt.crop.dead.Value && config.ClearDebris)
            {
                dirt.destroyCrop(showAnimation: true);
                didWork = true;
            }
            else if (dirt.crop == null && config.ClearTilledDirt)
            {
                if (dirt.performToolAction(pickaxe, 0, tile))
                    location.terrainFeatures.Remove(tile);
                didWork = true;
            }
        }

        return didWork;
    }

    private static bool ApplyAxe(GameLocation location, Farmer player, Axe axe, Vector2 tile, TractorConfig config)
    {
        int tileX = (int)tile.X;
        int tileY = (int)tile.Y;
        int pixelX = tileX * Game1.tileSize + Game1.tileSize / 2;
        int pixelY = tileY * Game1.tileSize + Game1.tileSize / 2;

        // 1. Clear twigs and weeds (never touch player machines/chests).
        if (config.ClearDebris && location.objects.TryGetValue(tile, out SObject? obj) && !IsProtectedPlayerObject(obj))
        {
            if (obj.IsTwig())
            {
                axe.DoFunction(location, pixelX, pixelY, 1, player);
                return true;
            }
            if (obj.IsWeeds())
            {
                obj.cutWeed(player);
                location.Objects.Remove(tile);
                return true;
            }
        }

        // 2. Chop stumps, hollow logs, giant crops, and green-rain bushes.
        if (config.ClearResourceClumps)
        {
            ResourceClump? clump = FindResourceClumpAt(location, tileX, tileY);
            if (clump != null && IsAxeResourceClump(clump))
            {
                if (clump.performToolAction(axe, 1, tile))
                    location.resourceClumps.Remove(clump);
                return true;
            }
        }

        // 3. Chop tree stumps, saplings, or live trees (if enabled), and clear dead crops.
        if (location.terrainFeatures.TryGetValue(tile, out TerrainFeature? tf))
        {
            if (tf is Tree tree && !tree.tapped.Value)
            {
                bool shouldChop = (config.ClearDebris && (tree.stump.Value || tree.growthStage.Value < 5))
                                  || config.ChopLiveTrees;
                if (shouldChop)
                {
                    if (tree.performToolAction(axe, 0, tile))
                        location.terrainFeatures.Remove(tile);
                    return true;
                }
            }
            else if (config.ClearDebris && tf is HoeDirt dirt && dirt.crop != null && dirt.crop.dead.Value)
            {
                dirt.destroyCrop(showAnimation: true);
                return true;
            }
        }

        return false;
    }

    private static bool ApplyWeaponOrScythe(GameLocation location, Farmer player, MeleeWeapon weapon, Vector2 tile, TractorConfig config)
    {
        bool isScythe = weapon.isScythe();
        bool didWork = false;
        int tileX = (int)tile.X;
        int tileY = (int)tile.Y;

        // 1. Harvest ready crops, clear dead crops, cut grass, and shake trees.
        if (location.terrainFeatures.TryGetValue(tile, out TerrainFeature? tf))
        {
            if (tf is HoeDirt dirt && dirt.crop != null)
            {
                if (dirt.crop.dead.Value && config.ClearDebris)
                {
                    dirt.destroyCrop(showAnimation: true);
                    didWork = true;
                }
                else if (config.AutoHarvestCrops && dirt.readyForHarvest())
                {
                    if (dirt.crop.harvest(tileX, tileY, dirt, isForcedScytheHarvest: isScythe))
                    {
                        if (!dirt.crop.RegrowsAfterHarvest())
                            dirt.destroyCrop(showAnimation: false);
                        didWork = true;
                    }
                }
            }
            else if (tf is Grass grass && config.ClearDebris)
            {
                if (grass.performToolAction(weapon, 0, tile))
                    location.terrainFeatures.Remove(tile);
                didWork = true;
            }
            else if (tf is FruitTree fruitTree && config.HarvestForageAndBushes && fruitTree.fruit.Count > 0)
            {
                fruitTree.shake(tile, doEvenIfStillShaking: true);
                didWork = true;
            }
            else if (tf is Tree tree && config.HarvestForageAndBushes && tree.hasSeed.Value && !tree.stump.Value && tree.growthStage.Value >= 5)
            {
                tree.shake(tile, doEvenIfStillShaking: true);
                didWork = true;
            }
        }

        // 2. Harvest weeds, spawned forage, and IndoorPot crops.
        if (location.objects.TryGetValue(tile, out SObject? obj))
        {
            if (obj is IndoorPot pot && pot.hoeDirt.Value is { } potDirt && potDirt.crop != null)
            {
                if (potDirt.crop.dead.Value && config.ClearDebris)
                {
                    potDirt.destroyCrop(showAnimation: true);
                    didWork = true;
                }
                else if (config.AutoHarvestCrops && potDirt.readyForHarvest())
                {
                    if (potDirt.crop.harvest(tileX, tileY, potDirt, isForcedScytheHarvest: isScythe))
                    {
                        if (!potDirt.crop.RegrowsAfterHarvest())
                            potDirt.destroyCrop(showAnimation: false);
                        didWork = true;
                    }
                }
            }
            else if (config.ClearDebris && obj.IsWeeds() && !IsProtectedPlayerObject(obj))
            {
                obj.cutWeed(player);
                location.Objects.Remove(tile);
                didWork = true;
            }
            else if (config.HarvestForageAndBushes && obj.IsSpawnedObject && obj.CanBeGrabbed && !obj.bigCraftable.Value)
            {
                int quality = location.GetHarvestSpawnedObjectQuality(player, obj.isForage(), tile);
                Item harvested = obj.getOne();
                harvested.Quality = quality;
                harvested.Stack = obj.Stack;

                if (player.addItemToInventoryBool(harvested))
                {
                    location.OnHarvestedForage(player, obj);
                    location.Objects.Remove(tile);
                    didWork = true;
                }
            }
        }

        // 3. Shake berry / tea bushes in bloom.
        if (config.HarvestForageAndBushes)
        {
            for (int i = location.largeTerrainFeatures.Count - 1; i >= 0; i--)
            {
                if (location.largeTerrainFeatures[i] is Bush bush
                    && bush.getBoundingBox().Contains(tileX * Game1.tileSize + Game1.tileSize / 2, tileY * Game1.tileSize + Game1.tileSize / 2)
                    && bush.readyForHarvest())
                {
                    bush.performUseAction(tile);
                    didWork = true;
                }
            }
        }

        return didWork;
    }

    private static bool ApplyHeldObjectToTile(GameLocation location, Farmer player, SObject heldObj, Vector2 tile, TractorConfig config)
    {
        if (!config.PlantSeedsAndFertilizer)
            return false;

        bool isSeed = heldObj.Category == SObject.SeedsCategory;
        bool isFertilizer = heldObj.Category == SObject.fertilizerCategory;
        if (!isSeed && !isFertilizer)
            return false;

        HoeDirt? dirt = GetHoeDirtAt(location, tile);
        if (dirt == null)
            return false;

        if (isSeed)
        {
            if (dirt.crop != null)
                return false;

            if (!dirt.canPlantThisSeedHere(heldObj.ItemId, isFertilizer: false))
                return false;

            if (dirt.plant(heldObj.ItemId, player, isFertilizer: false))
            {
                player.reduceActiveItemByOne();
                return true;
            }
            return false;
        }

        if (isFertilizer)
        {
            string fertId = heldObj.QualifiedItemId;
            if (dirt.CheckApplyFertilizerRules(fertId) != HoeDirtFertilizerApplyStatus.Okay)
                return false;

            if (dirt.plant(fertId, player, isFertilizer: true))
            {
                player.reduceActiveItemByOne();
                return true;
            }
        }

        return false;
    }

    private static HoeDirt? GetHoeDirtAt(GameLocation location, Vector2 tile)
    {
        if (location.terrainFeatures.TryGetValue(tile, out TerrainFeature? tf) && tf is HoeDirt dirt)
            return dirt;

        if (location.objects.TryGetValue(tile, out SObject? obj) && obj is IndoorPot pot)
            return pot.hoeDirt.Value;

        return null;
    }

    private static bool IsProtectedPlayerObject(SObject obj)
    {
        return obj is Chest
               || obj is IndoorPot
               || obj.bigCraftable.Value
               || obj.IsSprinkler()
               || obj.IsScarecrow()
               || obj.IsTapper();
    }

    private static ResourceClump? FindResourceClumpAt(GameLocation location, int tileX, int tileY)
    {
        for (int i = 0; i < location.resourceClumps.Count; i++)
        {
            ResourceClump clump = location.resourceClumps[i];
            if (clump.occupiesTile(tileX, tileY))
                return clump;
        }
        return null;
    }

    private static bool IsOccupiedByResourceClump(GameLocation location, int tileX, int tileY)
    {
        return FindResourceClumpAt(location, tileX, tileY) != null;
    }

    private static bool IsOccupiedByLargeTerrainFeature(GameLocation location, int tileX, int tileY)
    {
        int px = tileX * Game1.tileSize + Game1.tileSize / 2;
        int py = tileY * Game1.tileSize + Game1.tileSize / 2;
        for (int i = 0; i < location.largeTerrainFeatures.Count; i++)
        {
            if (location.largeTerrainFeatures[i].getBoundingBox().Contains(px, py))
                return true;
        }
        return false;
    }

    private static bool IsPickaxeResourceClump(ResourceClump clump)
    {
        if (clump is GiantCrop)
            return false;

        return clump.parentSheetIndex.Value is ResourceClump.boulderIndex
            or ResourceClump.meteoriteIndex
            or ResourceClump.mineRock1Index
            or ResourceClump.mineRock2Index
            or ResourceClump.mineRock3Index
            or ResourceClump.mineRock4Index
            or ResourceClump.quarryBoulderIndex;
    }

    private static bool IsAxeResourceClump(ResourceClump clump)
    {
        if (clump is GiantCrop)
            return true;

        return clump.parentSheetIndex.Value is ResourceClump.stumpIndex
            or ResourceClump.hollowLogIndex
            or ResourceClump.greenRainBush1Index
            or ResourceClump.greenRainBush2Index;
    }
}

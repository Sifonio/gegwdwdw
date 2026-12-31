using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.WorldBuilding;
using gegwdwdw.Content.Tiles;
using gegwdwdw.Content.Walls;

namespace gegwdwdw.Common.Systems
{
    public partial class AshenBiomeGen : ModSystem
    {
        internal static int SavedEvilMidFixer;
        internal static int SavedSnowLeft;
        internal static int SavedSnowRight;
        internal static int SavedDungeonLocation;

        internal static int GetBiomeWidth()
        {
            // ~420 (маленький), ~640 (средний), ~840 (большой)
            return (int)(420 * (Main.maxTilesX / 4200f));
        }

        public override void ModifyWorldGenTasks(List<GenPass> tasks, ref double totalWeight)
        {
            // 1. Защищаем базу (спавн), Данж и зону Пепельного биома от Порчи/Багрянца,
            // не мешая злу спавниться в остальной части мира
            int corruptionIndex = tasks.FindIndex(genpass => genpass.Name.Equals("Corruption"));
            if (corruptionIndex != -1)
            {
                tasks.Insert(corruptionIndex, new ProtectZonesFromEvilPass("Protect Zones From Evil", 0.01f));
                tasks.Insert(corruptionIndex + 2, new RestoreEvilZonesPass("Restore Evil Zones", 0.01f));
            }

            // 2. Генерируем Пепельный биом ПОСЛЕ финальной очистки мира,
            // чтобы ванильные брёвна (FallenLog), трава и лианы не появлялись поверх него
            int finalCleanupIndex = tasks.FindIndex(genpass => genpass.Name.Equals("Final Cleanup"));
            if (finalCleanupIndex != -1)
            {
                tasks.Insert(finalCleanupIndex + 1, new AshenBiomePass("Ashen Biome", 237.4298f));
            }
        }
    }

    public class ProtectZonesFromEvilPass : GenPass
    {
        public ProtectZonesFromEvilPass(string name, double loadWeight) : base(name, loadWeight) { }

        protected override void ApplyPass(GenerationProgress progress, GameConfiguration configuration)
        {
            AshenBiomeGen.SavedEvilMidFixer = GenVars.evilBiomeAvoidanceMidFixer;
            AshenBiomeGen.SavedSnowLeft = GenVars.snowOriginLeft;
            AshenBiomeGen.SavedSnowRight = GenVars.snowOriginRight;
            AshenBiomeGen.SavedDungeonLocation = GenVars.dungeonLocation;

            // Не даём злу спавниться на базе (в центре мира)
            GenVars.evilBiomeAvoidanceMidFixer = Math.Max(GenVars.evilBiomeAvoidanceMidFixer, 200);

            // Защищаем ТОЛЬКО сторону Данжа + будущий Пепельный биом
            int biomeWidth = AshenBiomeGen.GetBiomeWidth();
            int halfWorld = Main.maxTilesX / 2;

            int protectLeft;
            int protectRight;

            if (GenVars.dungeonSide < 0)
            {
                protectLeft = Math.Max(60, GenVars.dungeonLocation - 120);
                protectRight = Math.Min(halfWorld - 220, GenVars.dungeonLocation + biomeWidth + 140);
            }
            else
            {
                protectLeft = Math.Max(halfWorld + 220, GenVars.dungeonLocation - biomeWidth - 140);
                protectRight = Math.Min(Main.maxTilesX - 60, GenVars.dungeonLocation + 120);
            }

            if (protectRight > protectLeft)
            {
                if (GenVars.snowOriginRight > GenVars.snowOriginLeft)
                {
                    GenVars.snowOriginLeft = Math.Min(GenVars.snowOriginLeft, protectLeft);
                    GenVars.snowOriginRight = Math.Max(GenVars.snowOriginRight, protectRight);
                }
                else
                {
                    GenVars.snowOriginLeft = protectLeft;
                    GenVars.snowOriginRight = protectRight;
                }

                GenVars.dungeonLocation = (protectLeft + protectRight) / 2;
            }
        }
    }

    public class RestoreEvilZonesPass : GenPass
    {
        public RestoreEvilZonesPass(string name, double loadWeight) : base(name, loadWeight) { }

        protected override void ApplyPass(GenerationProgress progress, GameConfiguration configuration)
        {
            GenVars.evilBiomeAvoidanceMidFixer = AshenBiomeGen.SavedEvilMidFixer;
            GenVars.snowOriginLeft = AshenBiomeGen.SavedSnowLeft;
            GenVars.snowOriginRight = AshenBiomeGen.SavedSnowRight;
            GenVars.dungeonLocation = AshenBiomeGen.SavedDungeonLocation;
        }
    }

    public partial class AshenBiomePass : GenPass
    {
        public AshenBiomePass(string name, double loadWeight) : base(name, loadWeight) { }

        protected override void ApplyPass(GenerationProgress progress, GameConfiguration configuration)
        {
            progress.Message = "Создание Пепельного биома";

            ushort soilType = (ushort)ModContent.TileType<AshenSoilTile>();
            ushort stoneType = (ushort)ModContent.TileType<AshenStoneTile>();
            ushort grassType = (ushort)ModContent.TileType<AshenGrassTile>();

            ushort soilWallType = (ushort)ModContent.WallType<AshenSoilWall>();
            ushort stoneWallType = (ushort)ModContent.WallType<AshenStoneWall>();

            // 1. Определяем сторону мира, где находится Данж
            int dungeonX = Main.dungeonX;
            int dungeonY = Main.dungeonY;
            int dir = dungeonX < Main.maxTilesX / 2 ? 1 : -1;

            // 2. Ищем точный край входа в Данж со стороны центра мира
            int startX = dungeonX;
            int emptyColumns = 0;
            for (int step = 0; step < 120; step++)
            {
                int checkX = dungeonX + dir * step;
                if (!WorldGen.InWorld(checkX, dungeonY, 30))
                    break;

                bool foundDungeon = false;
                int minScanY = Math.Max(40, dungeonY - 35);
                int maxScanY = Math.Min(Main.maxTilesY - 50, dungeonY + 15);
                for (int y = minScanY; y <= maxScanY; y++)
                {
                    Tile t = Main.tile[checkX, y];
                    if ((t.HasTile && Main.tileDungeon[t.TileType]) || Main.wallDungeon[t.WallType])
                    {
                        foundDungeon = true;
                        break;
                    }
                }

                if (foundDungeon)
                {
                    startX = checkX;
                    emptyColumns = 0;
                }
                else
                {
                    emptyColumns++;
                    if (emptyColumns >= 15)
                        break;
                }
            }

            startX += dir * 10;

            // 3. Ширина биома (~3 Данжа) с масштабированием под размер мира
            int biomeWidth = AshenBiomeGen.GetBiomeWidth();
            int endX = startX + dir * biomeWidth;

            int centerLimit = Main.maxTilesX / 2 - dir * 120;
            if (dir == 1 && endX > centerLimit) endX = centerLimit;
            if (dir == -1 && endX < centerLimit) endX = centerLimit;

            int leftX = Math.Clamp(Math.Min(startX, endX), 60, Main.maxTilesX - 60);
            int rightX = Math.Clamp(Math.Max(startX, endX), 60, Main.maxTilesX - 60);
            int actualWidth = Math.Max(1, rightX - leftX);

            int maxDepth = (int)Main.rockLayer + 80;
            double noiseSeed = WorldGen.genRand.NextDouble() * 100.0;

            int edgeWidth = Math.Min(actualWidth / 4, Math.Clamp(actualWidth / 12, 32, 48));
            int edgeSeed = (int)(noiseSeed * 1000000);

            int[] lowerEdge = new int[actualWidth + 1];

            // 4. Полностью зачищаем чужие деревья (включая жёлтую иву, сакуру, пальмы, кактусы)
            // и заменяем блоки/стены внутри области биома
            for (int x = leftX; x <= rightX; x++)
            {
                int edgeDistance = Math.Min(x - leftX, rightX - x);
                double side = edgeWidth == 0 ? 1.0 : Math.Min(1.0, (double)edgeDistance / edgeWidth);
                double tNorm = (double)(x - leftX) / actualWidth;
                double depthCurve = Math.Sin(tNorm * Math.PI);
                int surfaceApprox = (int)Main.worldSurface;
                int wave = (int)(Math.Sin(x * 0.05 + noiseSeed) * 14);
                int bottomY = Math.Min(
                    Main.maxTilesY - 200,
                    (int)(surfaceApprox + 25 + (maxDepth - surfaceApprox) * Math.Pow(depthCurve, 0.55)) + wave
                );

                lowerEdge[x - leftX] = bottomY;
                for (int y = 40; y <= bottomY; y++)
                {
                    Tile tile = Main.tile[x, y];

                    if (Main.wallDungeon[tile.WallType])
                        continue;
                    if (tile.HasTile && IsProtectedTile(tile.TileType))
                        continue;

                    // Одна маска для грунта и стен. Растения обрабатываем целиком
                    // по прежним правилам, чтобы не разрезать стволы и кактусы.
                    double coverage = Math.Min(side, (bottomY - y) / 16.0);
                    if (coverage < 1.0 && !InAshenPatch(x, y, edgeSeed, coverage))
                    {
                        if (tile.HasTile && IsForeignTreeOrPlant(tile.TileType))
                            tile.ClearTile();
                        continue;
                    }

                    if (tile.WallType > 0 && !Main.wallHouse[tile.WallType])
                    {
                        tile.WallType = y < Main.worldSurface + 35 ? soilWallType : stoneWallType;
                    }

                    if (!tile.HasTile)
                        continue;

                    ushort type = tile.TileType;

                    if (type == TileID.BreakableIce)
                    {
                        // Этот же тип образует целые толщи хрупкого льда в пещерах.
                        // На воде убираем только крышку, в породе сохраняем рельеф.
                        Tile above = Main.tile[x, y - 1];
                        Tile below = Main.tile[x, y + 1];
                        if (above.HasTile && Main.tileContainer[above.TileType])
                            tile.TileType = (ushort)ModContent.TileType<AshenWoodTile>();
                        else if (below.LiquidAmount > 0 && below.LiquidType == LiquidID.Water &&
                            (!above.HasTile || above.TileType == TileID.WaterDrip))
                            tile.ClearTile();
                        else
                            tile.TileType = stoneType;
                        continue;
                    }

                    if (IsForeignTreeOrPlant(type))
                    {
                        tile.ClearTile();
                        continue;
                    }

                    if (type == TileID.Grass || type == TileID.CorruptGrass ||
                        type == TileID.CrimsonGrass || type == TileID.JungleGrass ||
                        type == TileID.CorruptJungleGrass || type == TileID.CrimsonJungleGrass ||
                        type == TileID.HallowedGrass)
                    {
                        tile.TileType = grassType;
                    }
                    else if (type == TileID.Dirt || type == TileID.ClayBlock ||
                             type == TileID.Mud || type == TileID.SnowBlock || type == TileID.Slush ||
                             type == TileID.Sand || type == TileID.HardenedSand ||
                             type == TileID.Ebonsand || type == TileID.Crimsand ||
                             type == TileID.CorruptHardenedSand || type == TileID.CrimsonHardenedSand)
                    {
                        tile.TileType = soilType;
                    }
                    else if (type == TileID.Stone || type == TileID.Ebonstone ||
                             type == TileID.Crimstone || type == TileID.IceBlock ||
                             type == TileID.CorruptIce || type == TileID.FleshIce || type == TileID.HallowedIce ||
                             type == TileID.Sandstone || type == TileID.CorruptSandstone ||
                             type == TileID.CrimsonSandstone)
                    {
                        tile.TileType = stoneType;
                    }

                    // Only replace the material. Preserve the vanilla tile shape,
                    // including existing slopes/half blocks, caves and liquid amounts.
                    // Do not flatten blocks or run another terrain-smoothing pass.
                }
            }

            // 5. Выращиваем пепельную траву на всей сухой открытой поверхности земли
            for (int x = leftX; x <= rightX; x++)
            {
                int surfaceLimit = (int)Main.worldSurface + 25;
                for (int y = 40; y < surfaceLimit; y++)
                {
                    Tile tile = Main.tile[x, y];
                    Tile above = Main.tile[x, y - 1];
                    if (tile.HasTile && tile.TileType == soilType && !above.HasTile && above.LiquidAmount == 0)
                    {
                        tile.TileType = grassType;
                    }
                }
            }

            // Расширяем сухие пещеры только в новой генерации, до пересчёта рамок.
            CarveGrottos(leftX, rightX, lowerEdge, edgeSeed, soilType, stoneType, soilWallType, stoneWallType);

            PlaceTreasuries(leftX, rightX, lowerEdge, edgeWidth, edgeSeed, soilType, stoneType, soilWallType, stoneWallType);

            // 6. Обновляем рамки и слияния всех блоков и стен биома
            for (int x = leftX - 2; x <= rightX + 2; x++)
            {
                for (int y = 40; y <= Math.Min(Main.maxTilesY - 50, maxDepth + 20); y++)
                {
                    if (WorldGen.InWorld(x, y, 5))
                    {
                        WorldGen.SquareTileFrame(x, y, true);
                        WorldGen.SquareWallFrame(x, y, true);
                    }
                }
            }

            // 7. Выращиваем срубаемые деревья AshenTree на сухих участках
            int lastTreeX = leftX + 4;
            for (int x = leftX + 8; x <= rightX - 8; x++)
            {
                if (x - lastTreeX < WorldGen.genRand.Next(7, 14))
                    continue;

                int groundY = -1;
                for (int y = 40; y < Main.worldSurface + 35; y++)
                {
                    Tile t = Main.tile[x, y];
                    if (t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType])
                    {
                        if (t.TileType == grassType || t.TileType == soilType)
                            groundY = y;
                        break;
                    }
                }

                if (groundY != -1 && CanGrowAshenTree(x, groundY, grassType, soilType))
                {
                    // Use naturally flat ground; never reshape a slope for a tree.
                    if (WorldGen.GrowTree(x, groundY))
                    {
                        lastTreeX = x;
                    }
                }
            }
        }

        // Связные пятна двух размеров, без дополнительных вызовов WorldGen.genRand.
        private static bool InAshenPatch(int x, int y, int seed, double coverage)
        {
            if (coverage <= 0.0)
                return false;

            double noise = 0.72 * PatchNoise(x, y, 7, 5, seed)
                         + 0.28 * PatchNoise(x, y, 3, 2, seed + 1);
            return noise < coverage;
        }

        private static double PatchNoise(int x, int y, int width, int height, int seed)
        {
            int u = x / width;
            int v = y / height;
            double tx = (double)(x % width) / width;
            double ty = (double)(y % height) / height;
            tx *= tx * (3 - 2 * tx);
            ty *= ty * (3 - 2 * ty);
            double a = Corner(u, v, seed) * (1 - tx) + Corner(u + 1, v, seed) * tx;
            double b = Corner(u, v + 1, seed) * (1 - tx) + Corner(u + 1, v + 1, seed) * tx;
            return a * (1 - ty) + b * ty;
        }

        private static double Corner(int u, int v, int seed)
        {
            unchecked
            {
                uint h = (uint)u * 0x9E3779B1u ^ (uint)v * 0x85EBCA77u ^ (uint)seed;
                h ^= h >> 16;
                h *= 0x7FEB352Du;
                h ^= h >> 15;
                h *= 0x846CA68Bu;
                return (h ^ (h >> 16)) / 4294967296.0;
            }
        }

        private static bool IsForeignTreeOrPlant(ushort type)
        {
            if (TileID.Sets.IsATreeTrunk[type] || TileID.Sets.IsVine[type] || Main.tileCut[type])
                return true;

            return type == TileID.Trees
                || type == TileID.VanityTreeYellowWillow
                || type == TileID.VanityTreeSakura
                || type == TileID.PalmTree
                || type == TileID.Cactus
                || type == TileID.RollingCactus
                || type == TileID.TreeAsh
                || type == TileID.Saplings
                || type == TileID.VanityTreeWillowSaplings
                || type == TileID.VanityTreeSakuraSaplings
                || type == TileID.FallenLog
                || type == TileID.Plants
                || type == TileID.Plants2
                || type == TileID.CorruptPlants
                || type == TileID.CrimsonPlants
                || type == TileID.CorruptThorns
                || type == TileID.CrimsonThorns
                || type == TileID.JunglePlants
                || type == TileID.JunglePlants2
                || type == TileID.OasisPlants
                || type == TileID.LilyPad
                || type == TileID.Cattail
                || type == TileID.Vines
                || type == TileID.VineFlowers
                || type == TileID.JungleVines
                || type == TileID.CorruptVines
                || type == TileID.CrimsonVines
                || type == TileID.HallowedVines
                || type == TileID.Sunflower
                || type == TileID.SmallPiles
                || type == TileID.LargePiles
                || type == TileID.LargePiles2
                || type == TileID.DyePlants
                || type == TileID.ImmatureHerbs
                || type == TileID.MatureHerbs
                || type == TileID.BloomingHerbs
                || type == TileID.MushroomPlants;
        }

        private static bool IsProtectedTile(ushort type)
        {
            return Main.tileDungeon[type]
                || Main.tileContainer[type]
                || TileID.Sets.BasicChest[type]
                || type == TileID.DemonAltar
                || type == TileID.ShadowOrbs;
        }

        private static bool CanGrowAshenTree(int centerX, int groundY, ushort grassType, ushort soilType)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                Tile ground = Main.tile[centerX + dx, groundY];
                Tile above = Main.tile[centerX + dx, groundY - 1];

                if (!ground.HasTile || (ground.TileType != grassType && ground.TileType != soilType))
                    return false;
                // Reject sloped/half-block supports instead of flattening them,
                // even if the subsequent GrowTree attempt would fail.
                if (ground.Slope != SlopeType.Solid || ground.IsHalfBlock)
                    return false;
                if (ground.LiquidAmount > 0 || above.LiquidAmount > 0)
                    return false;
                if (above.HasTile || above.WallType > 0)
                    return false;
            }
            return true;
        }
    }
}
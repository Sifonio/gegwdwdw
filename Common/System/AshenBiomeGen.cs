using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.WorldBuilding;
using gegwdwdw.Content.Tiles;
using gegwdwdw.Content.Walls;

namespace gegwdwdw.Common.Systems
{
    public class AshenBiomeGen : ModSystem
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

    public class AshenBiomePass : GenPass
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

            // 4. Полностью зачищаем чужие деревья (включая жёлтую иву, сакуру, пальмы, кактусы)
            // и заменяем блоки/стены внутри области биома
            for (int x = leftX; x <= rightX; x++)
            {
                double tNorm = (double)(x - leftX) / actualWidth;
                double depthCurve = Math.Sin(tNorm * Math.PI);
                int surfaceApprox = (int)Main.worldSurface;
                int wave = (int)(Math.Sin(x * 0.05 + noiseSeed) * 14);
                int bottomY = Math.Min(
                    Main.maxTilesY - 200,
                    (int)(surfaceApprox + 25 + (maxDepth - surfaceApprox) * Math.Pow(depthCurve, 0.55)) + wave
                );

                for (int y = 40; y <= bottomY; y++)
                {
                    Tile tile = Main.tile[x, y];

                    if (Main.wallDungeon[tile.WallType])
                        continue;
                    if (tile.HasTile && IsProtectedTile(tile.TileType))
                        continue;

                    if (tile.WallType > 0 && !Main.wallHouse[tile.WallType])
                    {
                        tile.WallType = y < Main.worldSurface + 35 ? soilWallType : stoneWallType;
                    }

                    if (!tile.HasTile)
                        continue;

                    ushort type = tile.TileType;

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
                             type == TileID.Mud || type == TileID.SnowBlock ||
                             type == TileID.Sand || type == TileID.HardenedSand ||
                             type == TileID.Ebonsand || type == TileID.Crimsand ||
                             type == TileID.CorruptHardenedSand || type == TileID.CrimsonHardenedSand)
                    {
                        tile.TileType = soilType;
                    }
                    else if (type == TileID.Stone || type == TileID.Ebonstone ||
                             type == TileID.Crimstone || type == TileID.IceBlock ||
                             type == TileID.CorruptIce || type == TileID.FleshIce ||
                             type == TileID.Sandstone || type == TileID.CorruptSandstone ||
                             type == TileID.CrimsonSandstone)
                    {
                        tile.TileType = stoneType;
                    }
                }
            }

            // 5. Формируем плавный «пустынный» ландшафт: пологие дюны, мелкие лужи и сглаженные склоны
            ShapeDesertLikeTerrain(leftX, rightX, soilType, grassType, soilWallType);

            // 6. Выращиваем пепельную траву на всей сухой открытой поверхности земли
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

            // 7. Обновляем рамки и слияния всех блоков и стен биома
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

            // 8. Выращиваем срубаемые деревья AshenTree на сухих участках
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
                    // Выравниваем 3 блока почвы под корни (на скошенных склонах деревья не растут)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        Tile g = Main.tile[x + dx, groundY];
                        g.Slope = SlopeType.Solid;
                        g.IsHalfBlock = false;
                        WorldGen.SquareTileFrame(x + dx, groundY, true);
                    }

                    if (WorldGen.GrowTree(x, groundY))
                    {
                        lastTreeX = x;
                    }
                }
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

        private static void ShapeDesertLikeTerrain(int leftX, int rightX, ushort soilType, ushort grassType, ushort soilWallType)
        {
            int width = rightX - leftX + 1;
            if (width < 30)
                return;

            int[] origY = new int[width];
            bool[] protectedCol = new bool[width];

            for (int i = 0; i < width; i++)
            {
                int x = leftX + i;
                origY[i] = FindSurfaceY(x);
                protectedCol[i] = IsProtectedColumn(x, origY[i]);
            }

            // Отступ защиты 6 блоков вокруг Данжа и сундуков
            bool[] paddedProtected = (bool[])protectedCol.Clone();
            for (int i = 0; i < width; i++)
            {
                if (!protectedCol[i])
                    continue;
                for (int k = Math.Max(0, i - 6); k <= Math.Min(width - 1, i + 6); k++)
                    paddedProtected[k] = true;
            }
            protectedCol = paddedProtected;

            int leftEdgeY = origY[0];
            int rightEdgeY = origY[width - 1];
            double phase1 = WorldGen.genRand.NextDouble() * Math.PI * 2.0;
            double phase2 = WorldGen.genRand.NextDouble() * Math.PI * 2.0;

            int[] targetY = new int[width];
            const int edgeBlend = 28;

            // 1. Строим плавную волнистую линию дюн с мягкой стыковкой на краях
            for (int i = 0; i < width; i++)
            {
                if (protectedCol[i])
                {
                    targetY[i] = origY[i];
                    continue;
                }

                float distEdge = Math.Min(i, width - 1 - i);
                float distProtected = edgeBlend;
                for (int d = 1; d < edgeBlend; d++)
                {
                    if ((i - d >= 0 && protectedCol[i - d]) || (i + d < width && protectedCol[i + d]))
                    {
                        distProtected = d;
                        break;
                    }
                }

                float w = MathHelper.Clamp(Math.Min(distEdge, distProtected) / edgeBlend, 0f, 1f);
                w = w * w * (3f - 2f * w); // Smoothstep

                float t = i / (float)(width - 1);
                double baseLine = MathHelper.Lerp(leftEdgeY, rightEdgeY, t);

                // Пологие «пустынные» волны с небольшой амплитудой
                double dune = Math.Sin(i * 0.038 + phase1) * 4.0 + Math.Sin(i * 0.088 + phase2) * 1.5;

                double desired = baseLine + dune;
                targetY[i] = (int)Math.Round(MathHelper.Lerp(origY[i], (float)desired, w));
            }

            // 2. Сглаживание профиля (2 прохода), чтобы не было резких ступенек
            for (int pass = 0; pass < 2; pass++)
            {
                int[] smoothed = (int[])targetY.Clone();
                for (int i = 2; i < width - 2; i++)
                {
                    if (protectedCol[i])
                        continue;
                    smoothed[i] = (int)Math.Round(
                        (targetY[i - 2] + targetY[i - 1] * 2 + targetY[i] * 3 + targetY[i + 1] * 2 + targetY[i + 2]) / 9.0
                    );
                }
                targetY = smoothed;
            }

            // 3. Добавляем 1-2 неглубокие лужи (как мелкие водоёмы в пустыне)
            int puddleCount = width > 220 ? 2 : 1;
            var puddles = new List<(int left, int right, int waterLevel)>();

            for (int p = 0; p < puddleCount; p++)
            {
                float frac = (p + 1f) / (puddleCount + 1f);
                int center = (int)(width * frac) + WorldGen.genRand.Next(-16, 17);
                int halfW = WorldGen.genRand.Next(10, 16);

                int pLeft = Math.Max(edgeBlend + 4, center - halfW);
                int pRight = Math.Min(width - 1 - edgeBlend - 4, center + halfW);
                if (pRight - pLeft < 10)
                    continue;

                bool hitsProtected = false;
                for (int i = pLeft - 2; i <= pRight + 2; i++)
                {
                    if (protectedCol[i])
                    {
                        hitsProtected = true;
                        break;
                    }
                }
                if (hitsProtected)
                    continue;

                int rimY = Math.Max(targetY[pLeft], targetY[pRight]);
                int waterLevel = rimY + 1;
                int puddleDepth = WorldGen.genRand.Next(2, 4); // 2-3 блока глубиной

                for (int i = pLeft + 1; i < pRight; i++)
                {
                    float norm = Math.Abs(i - center) / (float)Math.Max(1, halfW);
                    int bowlY = rimY + (int)Math.Round(Math.Cos(Math.Min(1f, norm) * Math.PI * 0.5) * (puddleDepth + 1));
                    if (bowlY > targetY[i])
                        targetY[i] = bowlY;
                }

                puddles.Add((pLeft, pRight, waterLevel));
            }

            // 4. Применяем новый профиль поверхности к миру
            for (int i = 0; i < width; i++)
            {
                if (protectedCol[i])
                    continue;

                int x = leftX + i;
                int surfY = targetY[i];
                int clearFrom = Math.Max(45, Math.Min(origY[i], surfY) - 35);

                // Срезаем всё лишнее выше новой поверхности
                for (int y = clearFrom; y < surfY; y++)
                {
                    Tile tile = Main.tile[x, y];
                    if (tile.HasTile && IsProtectedTile(tile.TileType))
                        continue;

                    tile.ClearTile();
                    tile.LiquidAmount = 0;
                    if (!Main.wallDungeon[tile.WallType])
                        tile.WallType = 0;
                }

                // Формируем плотную верхнюю корку почвы без ям и рваных пещер прямо под ногами
                int fillTo = Math.Min(Main.maxTilesY - 120, Math.Max(origY[i] + 8, surfY + 16));
                for (int y = surfY; y <= fillTo; y++)
                {
                    Tile tile = Main.tile[x, y];
                    if (tile.HasTile && IsProtectedTile(tile.TileType))
                        continue;

                    tile.HasTile = true;
                    tile.TileType = y == surfY ? grassType : soilType;
                    tile.Slope = SlopeType.Solid;
                    tile.IsHalfBlock = false;
                    tile.LiquidAmount = 0;

                    if (y >= surfY + 2 && tile.WallType == 0)
                        tile.WallType = soilWallType;
                }
            }

            // 5. Наполняем мелкие лужи водой и убираем траву со дна луж
            foreach (var (pLeft, pRight, waterLevel) in puddles)
            {
                for (int i = pLeft; i <= pRight; i++)
                {
                    int x = leftX + i;
                    int floorY = targetY[i];
                    if (floorY > waterLevel)
                    {
                        Main.tile[x, floorY].TileType = soilType;
                        for (int y = waterLevel; y < floorY; y++)
                        {
                            Tile t = Main.tile[x, y];
                            t.LiquidType = LiquidID.Water;
                            t.LiquidAmount = 255;
                        }
                    }
                }
            }

            // 6. Сглаживаем ступеньки в 45°-склоны (как в пустыне)
            for (int i = 1; i < width - 1; i++)
            {
                if (protectedCol[i])
                    continue;

                int x = leftX + i;
                int y = targetY[i];
                Tile.SmoothSlope(x, y, applyToNeighbors: false);
            }
        }

        private static int FindSurfaceY(int x)
        {
            int maxScan = Math.Min(Main.maxTilesY - 120, (int)Main.worldSurface + 60);
            for (int y = 45; y < maxScan; y++)
            {
                Tile t = Main.tile[x, y];
                if (t.HasTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType])
                    return y;
            }
            return (int)Main.worldSurface;
        }

        private static bool IsProtectedTile(ushort type)
        {
            return Main.tileDungeon[type]
                || Main.tileContainer[type]
                || TileID.Sets.BasicChest[type]
                || type == TileID.DemonAltar
                || type == TileID.ShadowOrbs;
        }

        private static bool IsProtectedColumn(int x, int surfaceY)
        {
            int fromY = Math.Max(40, surfaceY - 25);
            int toY = Math.Min(Main.maxTilesY - 100, surfaceY + 25);

            for (int y = fromY; y <= toY; y++)
            {
                Tile t = Main.tile[x, y];
                if (Main.wallDungeon[t.WallType])
                    return true;
                if (t.HasTile && IsProtectedTile(t.TileType))
                    return true;
            }
            return false;
        }

        private static bool CanGrowAshenTree(int centerX, int groundY, ushort grassType, ushort soilType)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                Tile ground = Main.tile[centerX + dx, groundY];
                Tile above = Main.tile[centerX + dx, groundY - 1];

                if (!ground.HasTile || (ground.TileType != grassType && ground.TileType != soilType))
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
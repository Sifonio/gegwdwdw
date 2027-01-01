using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.WorldBuilding;
using gegwdwdw.Content.Tiles;
using gegwdwdw.Content.Walls;

namespace gegwdwdw.Common.Systems
{
    public partial class AshenBiomePass
    {
        private static void PlaceNewCabins(int left, int right, int[] edge, int seed, ushort soil, ushort stone,
            ushort wood, ushort soilWall, ushort stoneWall, List<Rectangle> rooms)
        {
            // До двух, трёх или четырёх отдельных сокровищниц в зависимости от ширины биома.
            int target = Math.Max(1, (right - left) / 200);
            for (int n = 0; n < target; n++)
            {
                double best = 0;
                Rectangle site = default;
                for (int x = left + 52; x < right - 52; x++)
                for (int y = (int)Main.worldSurface + 42; y < edge[x - left] - 22; y++)
                {
                    if (!Main.tile[x, y].HasTile || Main.tile[x, y - 1].HasTile) continue;
                    var r = new Rectangle(x - 6, y - 6, 13, 7);
                    var gap = new Rectangle(x - 56, y - 44, 112, 88);
                    if (rooms.Exists(room => gap.Intersects(room))) continue;

                    // Оставляем запас над скатами крыши, под опорами и перед дверями.
                    int air = 0, ground = 0;
                    bool safe = true;
                    for (int i = x - 9; i <= x + 9 && safe; i++)
                    for (int j = y - 10; j <= y + 4; j++)
                    {
                        Tile t = Main.tile[i, j];
                        if (j >= edge[i - left] - 16 || t.LiquidAmount > 0 ||
                            t.RedWire || t.BlueWire || t.GreenWire || t.YellowWire ||
                            t.HasActuator || t.IsActuated ||
                            (t.HasTile && t.TileType != soil && t.TileType != stone) ||
                            (t.WallType != 0 && t.WallType != soilWall && t.WallType != stoneWall))
                        {
                            safe = false;
                            break;
                        }
                        if (j < y && !t.HasTile) air++;
                        if (j >= y && t.HasTile) ground++;
                    }
                    if (!safe || air < 88 || ground < 30) continue;
                    bool openLeft = !Main.tile[x - 8, y - 2].HasTile;
                    bool openRight = !Main.tile[x + 8, y - 2].HasTile;
                    if (!openLeft && !openRight) continue;
                    double score = air + ground + (openLeft && openRight ? 25 : 0) + Corner(x, y, seed) * 55;
                    if (score <= best || !GenVars.structures.CanPlace(r, 3)) continue;
                    // Даже одна стена пустыни в радиусе 15 меняет добычу в AddBuriedChest.
                    int chestX = ChestLeft(r, Corner(r.X, r.Y, seed) < .5);
                    if (HasDesertWall(chestX + 1, y)) continue;
                    best = score;
                    site = r;
                }
                if (best == 0) break;

                BuildCabin(site, wood, Corner(site.X, site.Y, seed) < .5);
                GenVars.structures.AddProtectedStructure(site, 3);
                rooms.Add(site);
            }
        }

        private static int ChestLeft(Rectangle r, bool mirror) => r.Left + (mirror ? 2 : 9);

        private static bool HasDesertWall(int x, int y)
        {
            for (int i = x - 15; i <= x + 15; i++)
            for (int j = y - 15; j <= y + 15; j++)
                if (Main.tile[i, j].WallType is WallID.Sandstone or WallID.HardenedSand)
                    return true;
            return false;
        }

        // На каждом подъёме соседним рядам нужен общий столбец. Продлеваем
        // верхний ряд наружу, чтобы под коньком осталось место для люстры 3x3.
        internal static int RoofY(int top, int distance) => top - (7 - distance) / 2;
        internal static bool RoofStep(int distance) => distance is 2 or 4 or 6;

        private static void BuildCabin(Rectangle r, ushort wood, bool mirror)
        {
            int floor = r.Bottom - 1;
            for (int x = r.Left - 1; x <= r.Right; x++)
            {
                int distance = Math.Abs(x - r.Center.X);
                int roof = RoofY(r.Top, distance);
                if (RoofStep(distance))
                    Main.tile[x, roof - 1].ResetToType(wood);
                for (int y = roof; y <= floor; y++)
                {
                    Tile t = Main.tile[x, y];
                    t.ClearTile();
                    if (y == roof || y == floor || (distance == 6 && y < floor - 3) ||
                        (y == r.Top && distance <= 5 && distance >= 4))
                        t.ResetToType(wood);
                    // Кадр стены шире блока. Оставляем его края под крышей, полом и косяками.
                    else if (distance < 6)
                        SetTreasuryWall(t);
                }
                if (distance == 5 || distance == 0)
                {
                    for (int y = floor + 1; y <= floor + 4 && !Main.tile[x, y].HasTile; y++)
                        Main.tile[x, y].ResetToType(wood);
                }
            }

            // Две зеркальные расстановки. Перед обеими дверьми есть место для створки.
            Place<AshenWoodDoorTile>(r.Left, floor - 3);
            Place<AshenWoodDoorTile>(r.Right - 1, floor - 3);
            Place<AshenWoodChandelierTile>(r.Center.X - 1, r.Top - 2);
            PlaceAshenChest(ChestLeft(r, mirror), floor - 2);
            Place<AshenWoodLampTile>(mirror ? r.Left + 5 : r.Left + 7, floor - 3);
        }
    }

    // У старых сокровищниц нет сохранённого списка координат. Оба варианта
    // планировки однозначно задают центр относительно левого края сундука.
    public sealed class AshenCabinRoofRepair : ModSystem
    {
        private bool roofsJoined;
        private bool shelvesRemoved;
        private bool wallsTrimmed;

        public override void ClearWorld() => roofsJoined = shelvesRemoved = wallsTrimmed = false;
        public override void PostWorldGen() => roofsJoined = shelvesRemoved = wallsTrimmed = true;

        public override void LoadWorldData(TagCompound tag)
        {
            roofsJoined = tag.GetBool("joinedRoofs");
            shelvesRemoved = tag.GetBool("removedCandleShelves");
            wallsTrimmed = tag.GetBool("trimmedTreasuryWalls");
        }

        public override void SaveWorldData(TagCompound tag)
        {
            tag["joinedRoofs"] = roofsJoined;
            tag["removedCandleShelves"] = shelvesRemoved;
            tag["trimmedTreasuryWalls"] = wallsTrimmed;
        }

        public override void PostWorldLoad()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return;
            if (!wallsTrimmed)
            {
                TrimTreasuryWalls();
                wallsTrimmed = true;
            }
            if (roofsJoined && shelvesRemoved) return;
            int chestType = ModContent.TileType<AshenWoodChestTile>();
            foreach (Chest chest in Main.chest)
            {
                if (chest == null || !WorldGen.InWorld(chest.x, chest.y, 14)) continue;
                Tile t = Main.tile[chest.x, chest.y];
                if (!t.HasTile || t.TileType != chestType || chest.y < Main.worldSurface) continue;
                Repair(chest.x + 4, chest.y - 4, mirror: true);
                Repair(chest.x - 3, chest.y - 4, mirror: false);
            }
            roofsJoined = shelvesRemoved = true;
        }

        // В старых мирах узнаём обшивку по стене генератора, даже если сундук уже забрали.
        private static void TrimTreasuryWalls()
        {
            if (Main.dungeonX <= 0) return;
            // Учитываем смещение начала биома от входа в данж и крайние комнаты хижин.
            bool dungeonOnLeft = Main.dungeonX < Main.maxTilesX / 2;
            int reach = AshenBiomeGen.GetBiomeWidth() + 180;
            int left = Math.Max(2, Main.dungeonX - (dungeonOnLeft ? 40 : reach));
            int right = Math.Min(Main.maxTilesX - 3, Main.dungeonX + (dungeonOnLeft ? reach : 40));
            int bottom = Math.Min(Main.maxTilesY - 3, (int)Main.rockLayer + 140);
            int wall = ModContent.WallType<AshenWoodWallUnsafe>();
            int wood = ModContent.TileType<AshenWoodTile>();
            int platform = ModContent.TileType<AshenWoodPlatformTile>();
            int door = ModContent.TileType<AshenWoodDoorTile>();
            int openDoor = ModContent.TileType<AshenWoodDoorOpenTile>();
            var border = new List<Point>();
            for (int x = left; x <= right; x++)
            for (int y = 40; y <= bottom; y++)
            {
                Tile t = Main.tile[x, y];
                if (t.WallType != wall || !t.HasUnactuatedTile || t.WallColor != 0 || t.TileColor != 0 || t.HasActuator)
                    continue;
                if (t.TileType != wood && t.TileType != platform && t.TileType != door && t.TileType != openDoor)
                    continue;
                if (Main.tile[x - 1, y].WallType != wall || Main.tile[x + 1, y].WallType != wall ||
                    Main.tile[x, y - 1].WallType != wall || Main.tile[x, y + 1].WallType != wall)
                    border.Add(new Point(x, y));
            }

            // Сначала определяем весь контур, иначе снятие первого ряда откроет следующий.
            foreach (Point p in border)
            {
                Tile t = Main.tile[p.X, p.Y];
                t.WallType = 0;
                WorldGen.SquareWallFrame(p.X, p.Y, true);
            }
        }

        private void Repair(int center, int top, bool mirror)
        {
            Tile light = Main.tile[center, top - 2];
            if (!light.HasTile || light.TileType != ModContent.TileType<AshenWoodChandelierTile>() ||
                light.TileFrameX % 54 != 18 || light.TileFrameY != 0) return;

            ushort wood = (ushort)ModContent.TileType<AshenWoodTile>();
            for (int dx = -7; dx <= 7; dx++)
            {
                int x = center + dx;
                if (!OriginalWood(x, AshenBiomePass.RoofY(top, Math.Abs(dx))) ||
                    !OriginalWood(x, top + 6)) return;
            }

            if (!shelvesRemoved)
                RemoveCandleShelf(mirror ? center + 3 : center - 3, top + 4);
            if (roofsJoined) return;

            for (int dx = -6; dx <= 6; dx++)
            {
                int d = Math.Abs(dx);
                if (!AshenBiomePass.RoofStep(d)) continue;
                int x = center + dx, y = AshenBiomePass.RoofY(top, d) - 1;
                Tile t = Main.tile[x, y];
                if (t.HasTile || t.LiquidAmount != 0 || t.HasActuator || t.IsActuated ||
                    t.RedWire || t.BlueWire || t.GreenWire || t.YellowWire ||
                    t.TileColor != 0 || t.WallColor != 0 ||
                    (t.WallType != 0 && t.WallType != ModContent.WallType<AshenStoneWall>() &&
                     t.WallType != ModContent.WallType<AshenSoilWall>())) continue;
                t.ResetToType(wood);
                WorldGen.SquareTileFrame(x, y, true);
            }

            bool OriginalWood(int x, int y)
            {
                Tile t = Main.tile[x, y];
                return t.HasUnactuatedTile && t.TileType == wood && !t.HasActuator &&
                    !t.IsHalfBlock && t.Slope == SlopeType.Solid && t.TileColor == 0;
            }
        }

        private static void RemoveCandleShelf(int x, int y)
        {
            Tile shelf = Main.tile[x, y];
            Tile candle = Main.tile[x, y - 1];
            int platform = ModContent.TileType<AshenWoodPlatformTile>();
            int wall = ModContent.WallType<AshenWoodWallUnsafe>();
            if (!Original(shelf, platform) || !Original(candle, ModContent.TileType<AshenWoodCandleTile>())) return;

            // Игрок мог продлить одиночную полку в мостик.
            if (IsPlatform(Main.tile[x - 1, y]) || IsPlatform(Main.tile[x + 1, y])) return;

            candle.ClearTile();
            shelf.ClearTile();
            WorldGen.SquareTileFrame(x, y);

            bool Original(Tile t, int type) =>
                t.HasUnactuatedTile && t.TileType == type && t.WallType == wall && t.TileColor == 0 &&
                t.Slope == SlopeType.Solid && !t.IsHalfBlock && !t.HasActuator &&
                !t.RedWire && !t.BlueWire && !t.GreenWire && !t.YellowWire;

            static bool IsPlatform(Tile t) => t.HasTile && TileID.Sets.Platforms[t.TileType];
        }
    }
}

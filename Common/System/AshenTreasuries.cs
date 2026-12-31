using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.Biomes.CaveHouse;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;
using Terraria.WorldBuilding;
using gegwdwdw.Content.Tiles;

namespace gegwdwdw.Common.Systems
{
    public partial class AshenBiomeGen
    {
        // Координаты нужны только между ванильной генерацией хижин и нашим проходом.
        // К этому моменту уже известна настоящая граница биома со всеми изгибами.
        internal readonly List<List<Rectangle>> IceHouses = new();

        public override void Load() => On_HouseBuilder.Place += RememberHouse;
        public override void Unload() => On_HouseBuilder.Place -= RememberHouse;
        public override void PreWorldGen() => IceHouses.Clear();
        public override void PostWorldGen()
        {
            IceHouses.Clear();
            ClearLakeIce();
        }

        private void RememberHouse(On_HouseBuilder.orig_Place orig, HouseBuilder house,
            HouseBuilderContext context, StructureMap structures)
        {
            orig(house, context, structures);
            if (WorldGen.gen && house is IceHouseBuilder)
                IceHouses.Add(new List<Rectangle>(house.Rooms));
        }
    }

    public partial class AshenBiomePass
    {
        private const int FrozenChestStyle = 11;
        private const int GoldChestStyle = 1;

        private static void PlaceTreasuries(int left, int right, int[] edge, int edgeWidth, int seed,
            ushort soil, ushort stone, ushort soilWall, ushort stoneWall)
        {
            ushort wood = (ushort)ModContent.TileType<AshenWoodTile>();
            var rooms = new List<Rectangle>();
            int houses = 0;
            bool Inside(int x, int y)
            {
                if (x < left || x > right || y < 40 || Main.wallDungeon[Main.tile[x, y].WallType]) return false;
                double side = edgeWidth == 0 ? 1 : (double)Math.Min(x - left, right - x) / edgeWidth;
                double coverage = Math.Min(side, (edge[x - left] - y) / 16.0);
                return coverage >= 1 || InAshenPatch(x, y, seed, coverage);
            }

            // Меняем сразу все этажи одной постройки, сохраняя лестницы и проходы.
            foreach (var house in ModContent.GetInstance<AshenBiomeGen>().IceHouses)
            {
                if (!house.Exists(r => Inside(r.Center.X, r.Center.Y))) continue;
                houses++;
                foreach (Rectangle r in house)
                {
                    rooms.Add(r);
                    RefitRoom(r, wood, soil, stone, stoneWall);
                }
            }

            // Есть и одиночные ледяные сундуки вне хижин. Не меняем остальные
            // виды контейнеров, включая ловушки, сундуки данжа и сундуки в воде.
            for (int i = 0; i < Main.chest.Length; i++)
            {
                Chest c = Main.chest[i];
                if (c == null) continue;
                Tile t = Main.tile[c.x, c.y];
                if (!t.HasTile || t.TileType != TileID.Containers || t.TileFrameX != FrozenChestStyle * 36 ||
                    (!Inside(c.x, c.y) && !rooms.Exists(r => r.Contains(c.x, c.y))))
                    continue;
                PlaceAshenChest(c.x, c.y, i);
            }

            // В мирах, где снег не дошёл до данжа, тоже будут пепельные домики.
            PlaceNewCabins(left, right, edge, seed, soil, stone, wood, soilWall, stoneWall, rooms, houses);
        }

        // x,y — левый верхний угол. Стиль 1 задаёт обычную подземную добычу,
        // включая выбор по глубине и случайные модификаторы. У нашего спрайта
        // один стиль, поэтому после заполнения оставляем только локальные кадры.
        private static bool PlaceAshenChest(int x, int y, int previous = -1)
        {
            if (!WorldGen.SolidTile(x, y + 2) || !WorldGen.SolidTile(x + 1, y + 2)) return false;
            Chest old = previous >= 0 ? Main.chest[previous] : null;
            if (old != null)
            {
                Main.chest[previous] = null;
                SetChestActive(false);
            }

            ushort type = (ushort)ModContent.TileType<AshenWoodChestTile>();
            if (!WorldGen.AddBuriedChest(x + 1, y + 2, 0, false, GoldChestStyle, false, type))
            {
                // Если соседняя ловушка препятствует установке, вернём исходный сундук.
                if (old != null)
                {
                    Main.chest[previous] = old;
                    SetChestActive(true);
                }
                return false;
            }
            for (int i = 0; i < 2; i++)
            for (int j = 0; j < 2; j++)
            {
                Tile tile = Main.tile[x + i, y + j];
                tile.TileType = type;
                tile.TileFrameX = (short)(18 * i);
                tile.TileFrameY = (short)(18 * j);
            }
            return true;

            void SetChestActive(bool active)
            {
                for (int i = x; i < x + 2; i++)
                for (int j = y; j < y + 2; j++)
                {
                    Tile part = Main.tile[i, j];
                    part.HasTile = active;
                }
            }
        }

        private static void RefitRoom(Rectangle r, ushort wood, ushort soil, ushort stone, ushort wall)
        {
            for (int x = r.Left; x < r.Right; x++)
            {
                for (int y = r.Top; y < r.Bottom; y++)
                {
                    Tile t = Main.tile[x, y];
                    if (Main.wallDungeon[t.WallType]) continue;
                    bool frame = x == r.Left || x == r.Right - 1 || y == r.Top || y == r.Bottom - 1;
                    if (t.WallType == WallID.BorealWood || (!frame && t.WallType == 0))
                        Panel(x, y, r, wall);
                    if (!t.HasTile) continue;
                    int id = t.TileType;
                    if (id == TileID.BorealWood || (frame && (id == soil || id == stone ||
                        id is TileID.SnowBlock or TileID.IceBlock)))
                        t.TileType = wood;
                    else if (id == TileID.Platforms)
                    {
                        t.TileType = (ushort)ModContent.TileType<AshenWoodPlatformTile>();
                        t.TileFrameY = 0;
                    }
                    else if (id == TileID.IceMachine)
                        t.ClearTile();
                    else
                        RefitFurniture(t);
                }

                for (int y = r.Bottom; y < Main.maxTilesY - 5; y++)
                {
                    Tile beam = Main.tile[x, y];
                    if (!beam.HasTile || beam.TileType != TileID.BorealBeam) break;
                    beam.TileType = TileID.WoodenBeam;
                    beam.TileColor = PaintID.GrayPaint;
                }
            }

            // У части разрушенных домиков выходом служил пролом в ледяной стене.
            // После ремонта оставляем дверь там, где снаружи открывается пещера.
            AddEntrance(r.Left, -1, r.Bottom - 1, wood, soil, stone);
            AddEntrance(r.Right - 1, 1, r.Bottom - 1, wood, soil, stone);

            // Свободные места под потолком и у пола, не вытесняем уже стоящие объекты.
            for (int x = r.Left + 2; x < r.Right - 2; x++)
                if (Place<AshenWoodLanternTile>(x, r.Top + 1)) break;
            for (int x = r.Right - 5; x > r.Left + 1; x--)
                if (Place<AshenWoodWorkBenchTile>(x, r.Bottom - 2))
                {
                    Place<AshenWoodChairTile>(x - 1, r.Bottom - 3, 1);
                    break;
                }
        }

        private static void AddEntrance(int x, int dx, int floor, ushort wood, ushort soil, ushort stone)
        {
            if (!WorldGen.SolidTile(x, floor) || !WorldGen.SolidTile(x, floor - 4)) return;
            bool exposed = false;
            for (int y = floor - 3; y < floor; y++)
            {
                Tile t = Main.tile[x, y];
                Tile outside = Main.tile[x + dx, y];
                if (!t.HasTile || t.TileType != wood || t.HasActuator ||
                    (outside.HasTile && outside.TileType != soil && outside.TileType != stone) ||
                    outside.LiquidAmount != 0 || outside.HasActuator || Main.wallDungeon[outside.WallType] ||
                    outside.RedWire || outside.BlueWire || outside.GreenWire || outside.YellowWire)
                    return;
                if (!outside.HasTile) exposed = true;
            }
            if (!exposed || Main.tile[x + dx, floor - 4].HasTile) return;
            for (int y = floor - 3; y < floor; y++) Main.tile[x, y].ClearTile();
            if (Place<AshenWoodDoorTile>(x, floor - 3))
            {
                for (int y = floor - 3; y < floor; y++) Main.tile[x + dx, y].ClearTile();
            }
            else
            {
                for (int y = floor - 3; y < floor; y++) Main.tile[x, y].ResetToType(wood);
            }
        }

        private static void RefitFurniture(Tile t)
        {
            int type = t.TileType switch
            {
                TileID.ClosedDoor => ModContent.TileType<AshenWoodDoorTile>(),
                TileID.Chairs => ModContent.TileType<AshenWoodChairTile>(),
                TileID.Tables => ModContent.TileType<AshenWoodTableTile>(),
                TileID.WorkBenches => ModContent.TileType<AshenWoodWorkBenchTile>(),
                TileID.Pianos => ModContent.TileType<AshenWoodPianoTile>(),
                TileID.Bookcases => ModContent.TileType<AshenWoodBookcaseTile>(),
                TileID.Chandeliers => ModContent.TileType<AshenWoodChandelierTile>(),
                TileID.HangingLanterns => ModContent.TileType<AshenWoodLanternTile>(),
                TileID.Lamps => ModContent.TileType<AshenWoodLampTile>(),
                _ => 0
            };
            if (type == 0) return;
            TileObjectData data = TileObjectData.GetTileData(type, 0);
            t.TileFrameX %= (short)(t.TileType == TileID.Chairs ? 36 : data.CoordinateFullWidth);
            t.TileFrameY %= (short)data.CoordinateFullHeight;
            t.TileType = (ushort)type;
        }

        private static void Panel(int x, int y, Rectangle r, ushort wall)
        {
            Tile t = Main.tile[x, y];
            bool trim = x == r.Left + 1 || x == r.Right - 2 || y == r.Top + 1;
            t.WallType = trim ? WallID.Wood : wall;
            t.WallColor = trim ? PaintID.GrayPaint : (byte)0;
        }

        private static bool Place<T>(int x, int y, int direction = -1) where T : ModTile
        {
            int type = ModContent.TileType<T>();
            TileObjectData data = TileObjectData.GetTileData(type, 0);
            return WorldGen.PlaceObject(x + data.Origin.X, y + data.Origin.Y, type, true, direction: direction);
        }
    }
}

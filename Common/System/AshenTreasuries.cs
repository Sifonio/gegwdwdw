using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.Biomes.CaveHouse;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;
using Terraria.WorldBuilding;
using gegwdwdw.Content.Tiles;
using gegwdwdw.Content.Walls;

namespace gegwdwdw.Common.Systems
{
    public partial class AshenBiomeGen
    {
        // Координаты нужны только между ванильной генерацией хижин и нашим проходом.
        // К этому моменту уже известна настоящая граница биома со всеми изгибами.
        internal readonly List<HouseBuilder> CaveHouses = new();

        public override void Load() => On_HouseBuilder.Place += RememberHouse;
        public override void Unload() => On_HouseBuilder.Place -= RememberHouse;
        public override void PreWorldGen() => CaveHouses.Clear();
        public override void PostWorldGen()
        {
            CaveHouses.Clear();
            ClearLakeIce();
        }

        private void RememberHouse(On_HouseBuilder.orig_Place orig, HouseBuilder house,
            HouseBuilderContext context, StructureMap structures)
        {
            orig(house, context, structures);
            if (WorldGen.gen && house.IsValid && house.GetType().Assembly == typeof(HouseBuilder).Assembly)
                CaveHouses.Add(house);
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

            bool Inside(int x, int y)
            {
                if (x < left || x > right || y < 40 || y > edge[x - left]) return false;
                Tile t = Main.tile[x, y];
                if (Main.wallDungeon[t.WallType] || (t.HasTile && Main.tileDungeon[t.TileType])) return false;
                double side = edgeWidth == 0 ? 1 : (double)Math.Min(x - left, right - x) / edgeWidth;
                double coverage = Math.Min(side, (edge[x - left] - y) / 16.0);
                return coverage >= 1 || InAshenPatch(x, y, seed, coverage);
            }

            bool RoomInside(Rectangle room)
            {
                if (room.Right <= left || room.Left > right) return false;
                Point center = room.Center;
                Tile t = Main.tile[center.X, center.Y];
                if (Main.wallDungeon[t.WallType] || (t.HasTile && Main.tileDungeon[t.TileType])) return false;
                if (Inside(center.X, center.Y)) return true;

                // На рваной границе центр может попасть в маленький островок исходной породы.
                int covered = 0;
                for (int x = room.Left; x < room.Right; x++)
                for (int y = room.Top; y < room.Bottom; y++)
                    if (Inside(x, y)) covered++;
                return covered * 2 > room.Width * room.Height;
            }

            // Меняем сразу все этажи одной постройки, сохраняя лестницы и проходы.
            foreach (HouseBuilder house in ModContent.GetInstance<AshenBiomeGen>().CaveHouses)
            {
                if (!house.Rooms.Any(RoomInside)) continue;
                foreach (Rectangle r in house.Rooms)
                {
                    rooms.Add(r);
                    RefitRoom(r, house, wood, soil, stone);
                }
            }

            // Ледяные сундуки в хижинах и отдельно по-прежнему получают подземную добычу.
            for (int i = 0; i < Main.chest.Length; i++)
            {
                Chest c = Main.chest[i];
                if (c == null) continue;
                Tile t = Main.tile[c.x, c.y];
                if (!t.HasTile || t.TileType != TileID.Containers || t.TileFrameX != FrozenChestStyle * 36 ||
                    Main.wallDungeon[t.WallType] ||
                    (!Inside(c.x, c.y) && !rooms.Exists(r => r.Contains(c.x, c.y))))
                    continue;
                PlaceAshenChest(c.x, c.y, i);
            }

            // Перестроенные комнаты резервируют место, но не вытесняют домики со скатной крышей.
            PlaceNewCabins(left, right, edge, seed, soil, stone, wood, soilWall, stoneWall, rooms);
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
            SetAshenChestFrames(x, y);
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

        private static void SetAshenChestFrames(int x, int y)
        {
            ushort type = (ushort)ModContent.TileType<AshenWoodChestTile>();
            for (int i = 0; i < 2; i++)
            for (int j = 0; j < 2; j++)
            {
                Tile tile = Main.tile[x + i, y + j];
                tile.TileType = type;
                tile.TileFrameX = (short)(18 * i);
                tile.TileFrameY = (short)(18 * j);
            }
        }

        // Меняем тип всех четырёх тайлов вместе. Запись Chest и добыча остаются на месте.
        private static void RefitChest(int x, int y, Rectangle room, HouseBuilder house)
        {
            Tile chest = Main.tile[x, y];
            if (chest.TileFrameY != 0 || chest.TileFrameX % 36 != 0 || !room.Contains(x + 1, y + 1)) return;
            int style = chest.TileFrameX / 36;
            if (chest.TileType == TileID.Containers && style == FrozenChestStyle) return;
            bool ordinary = chest.TileType == TileID.Containers && (style == 0 || style == GoldChestStyle);
            bool themed = chest.TileType == (house.UsesContainers2 ? TileID.Containers2 : TileID.Containers) &&
                style == house.ChestStyle;
            if ((!ordinary && !themed) || Chest.FindChest(x, y) < 0) return;

            for (int i = 0; i < 2; i++)
            for (int j = 0; j < 2; j++)
            {
                Tile part = Main.tile[x + i, y + j];
                if (!part.HasTile || part.TileType != chest.TileType || Main.wallDungeon[part.WallType] ||
                    part.TileFrameX != style * 36 + i * 18 || part.TileFrameY != j * 18) return;
            }
            SetAshenChestFrames(x, y);
        }

        private static void RefitRoom(Rectangle r, HouseBuilder house, ushort wood, ushort soil, ushort stone)
        {
            for (int x = r.Left; x < r.Right; x++)
            {
                for (int y = r.Top; y < r.Bottom; y++)
                {
                    Tile t = Main.tile[x, y];
                    if (Main.wallDungeon[t.WallType] || (t.HasTile && Main.tileDungeon[t.TileType])) continue;
                    bool frame = x == r.Left || x == r.Right - 1 || y == r.Top || y == r.Bottom - 1;
                    // Под общим перекрытием фон продолжается за лестницами и платформами.
                    if (!frame || SharedFloor(x, y))
                        SetTreasuryWall(t);
                    else if (t.WallType == house.WallType)
                    {
                        t.WallType = 0;
                        t.WallColor = 0;
                    }
                    if (!t.HasTile) continue;
                    int id = t.TileType;
                    if (id is TileID.Containers or TileID.Containers2)
                        RefitChest(x, y, r, house);
                    else if (id == house.TileType || id is TileID.WoodBlock or TileID.BorealWood ||
                        (frame && (id == soil || id == stone || id is TileID.SnowBlock or TileID.IceBlock)))
                    {
                        t.TileType = wood;
                        t.TileColor = 0;
                    }
                    else if (id == TileID.Platforms)
                    {
                        t.TileType = (ushort)ModContent.TileType<AshenWoodPlatformTile>();
                        t.TileFrameY = 0;
                    }
                    else if (id is TileID.IceMachine or TileID.Chairs or TileID.Tables or TileID.Tables2 or TileID.WorkBenches)
                        t.ClearTile();
                    else
                        RefitFurniture(t);
                }

                for (int y = r.Bottom; y < Main.maxTilesY - 5; y++)
                {
                    Tile beam = Main.tile[x, y];
                    if (!beam.HasTile || house.BeamType == 0 || beam.TileType != house.BeamType ||
                        Main.wallDungeon[beam.WallType]) break;
                    beam.TileType = TileID.WoodenBeam;
                    beam.TileColor = PaintID.GrayPaint;
                }
            }

            // У части разрушенных домиков выходом служил пролом в стене.
            // После ремонта оставляем дверь там, где снаружи открывается пещера.
            AddEntrance(r.Left, -1, r.Bottom - 1, wood, soil, stone);
            AddEntrance(r.Right - 1, 1, r.Bottom - 1, wood, soil, stone);

            // Подвешиваем фонарь на свободном участке потолка.
            for (int x = r.Left + 2; x < r.Right - 2; x++)
                if (Place<AshenWoodLanternTile>(x, r.Top + 1)) break;

            bool SharedFloor(int x, int y)
            {
                if (x == r.Left || x == r.Right - 1) return false;
                return house.Rooms.Any(other => x > other.Left && x < other.Right - 1 &&
                    ((y == r.Top && y == other.Bottom - 1) || (y == r.Bottom - 1 && y == other.Top)));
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
                TileID.Pianos => ModContent.TileType<AshenWoodPianoTile>(),
                TileID.Bookcases => ModContent.TileType<AshenWoodBookcaseTile>(),
                TileID.Chandeliers => ModContent.TileType<AshenWoodChandelierTile>(),
                TileID.HangingLanterns => ModContent.TileType<AshenWoodLanternTile>(),
                TileID.Lamps => ModContent.TileType<AshenWoodLampTile>(),
                _ => 0
            };
            if (type == 0) return;
            TileObjectData data = TileObjectData.GetTileData(type, 0);
            t.TileFrameX %= (short)data.CoordinateFullWidth;
            t.TileFrameY %= (short)data.CoordinateFullHeight;
            t.TileType = (ushort)type;
        }

        private static void SetTreasuryWall(Tile t)
        {
            t.WallType = (ushort)ModContent.WallType<AshenWoodWallUnsafe>();
            t.WallColor = 0;
        }

        private static bool Place<T>(int x, int y, int direction = -1) where T : ModTile
        {
            int type = ModContent.TileType<T>();
            TileObjectData data = TileObjectData.GetTileData(type, 0);
            return WorldGen.PlaceObject(x + data.Origin.X, y + data.Origin.Y, type, true, direction: direction);
        }
    }
}

using gegwdwdw.Content.Items.Placeable;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Tiles
{
    public class AshenGrassTile : ModTile
    {
        public override void SetDrawPositions(int i, int j, ref int width, ref int offsetY,
            ref int height, ref short tileFrameX, ref short tileFrameY)
        {
            AshenTerrainFrames.Check(i, j, ref tileFrameX, ref tileFrameY);
        }

        public override void SetStaticDefaults()
        {
            Main.tileSolid[Type] = true;
            Main.tileBlockLight[Type] = true;

            int soilType = ModContent.TileType<AshenSoilTile>();
            int stoneType = ModContent.TileType<AshenStoneTile>();

            // Взаимное бесшовное слияние травы с пепельной землёй, камнем и обычной землёй
            Main.tileMerge[Type][soilType] = true;
            Main.tileMerge[soilType][Type] = true;

            Main.tileMerge[Type][stoneType] = true;
            Main.tileMerge[stoneType][Type] = true;

            Main.tileMerge[Type][TileID.Dirt] = true;
            Main.tileMerge[TileID.Dirt][Type] = true;

            TileID.Sets.Grass[Type] = true;
            TileID.Sets.Conversion.Grass[Type] = true;
            TileID.Sets.NeedsGrassFraming[Type] = true;
            TileID.Sets.NeedsGrassFramingDirt[Type] = soilType;

            DustType = DustID.Ash;
            HitSound = SoundID.Dig;
            AddMapEntry(new Color(74, 84, 64), ModContent.GetInstance<AshenGrassItem>().DisplayName);
        }

        public override void PostSetupTileMerge()
        {
            // Стыкуем только пары «пепельный блок — природная порода».
            int[] ashen = { Type, ModContent.TileType<AshenSoilTile>(), ModContent.TileType<AshenStoneTile>() };
            int[] natural =
            {
                TileID.Sand, TileID.HardenedSand, TileID.Sandstone,
                TileID.Dirt, TileID.Grass, TileID.Stone, TileID.ClayBlock,
                TileID.Mud, TileID.JungleGrass, TileID.SnowBlock, TileID.IceBlock,
                TileID.Ebonsand, TileID.Crimsand, TileID.CorruptHardenedSand,
                TileID.CrimsonHardenedSand, TileID.CorruptSandstone, TileID.CrimsonSandstone,
                TileID.Ebonstone, TileID.Crimstone, TileID.CorruptIce, TileID.FleshIce,
                TileID.CorruptGrass, TileID.CrimsonGrass, TileID.HallowedGrass,
                TileID.CorruptJungleGrass, TileID.CrimsonJungleGrass
            };

            foreach (int block in ashen)
                foreach (int neighbor in natural)
                {
                    Main.tileMerge[block][neighbor] = true;
                    Main.tileMerge[neighbor][block] = true;
                }
        }

        // При ударе киркой трава счищается и превращается обратно в пепельную землю
        public override void KillTile(int i, int j, ref bool fail, ref bool effectOnly, ref bool noItem)
        {
            if (!effectOnly)
            {
                fail = true;
                Main.tile[i, j].TileType = (ushort)ModContent.TileType<AshenSoilTile>();
                WorldGen.SquareTileFrame(i, j, true);
            }
        }

        // Медленное распространение травы на соседнюю открытую пепельную землю
        public override void RandomUpdate(int i, int j)
        {
            int soilType = ModContent.TileType<AshenSoilTile>();

            for (int x = i - 1; x <= i + 1; x++)
            {
                for (int y = j - 1; y <= j + 1; y++)
                {
                    if ((x == i && y == j) || !WorldGen.InWorld(x, y, 2))
                        continue;

                    Tile target = Main.tile[x, y];
                    if (target.HasTile && target.TileType == soilType && HasExposedAir(x, y))
                    {
                        if (Main.rand.NextBool(4))
                        {
                            target.TileType = Type;
                            WorldGen.SquareTileFrame(x, y, true);
                            if (Main.netMode == NetmodeID.Server)
                                NetMessage.SendTileSquare(-1, x, y, 1);
                        }
                    }
                }
            }
        }

        private static bool HasExposedAir(int i, int j)
        {
            for (int x = i - 1; x <= i + 1; x++)
            {
                for (int y = j - 1; y <= j + 1; y++)
                {
                    if (x == i && y == j)
                        continue;

                    if (!Main.tile[x, y].HasTile || !Main.tileSolid[Main.tile[x, y].TileType])
                        return true;
                }
            }
            return false;
        }
    }

    internal static class AshenTerrainFrames
    {
        // Все три текстуры имеют размер 288 × 270. Кадр 16 × 16, шаг 18.
        // Меняем только координаты отрисовки, не трогая данные мира.
        internal static void Check(int i, int j, ref short x, ref short y)
        {
            if (x >= 0 && y >= 0 && x + 16 <= 288 && y + 16 <= 270)
                return;

            bool top = !Solid(i, j - 1);
            bool bottom = !Solid(i, j + 1);
            bool left = !Solid(i - 1, j);
            bool right = !Solid(i + 1, j);
            int variant = (i + 2 * j) % 3;
            int column, row;

            if (top && bottom)
            {
                if (left && right)
                    (column, row) = (9 + variant, 3);
                else if (left || right)
                    (column, row) = (left ? 9 : 12, variant);
                else
                    (column, row) = (6 + variant, 4);
            }
            else if (top || bottom)
            {
                if (left && right)
                    (column, row) = (6 + variant, top ? 0 : 3);
                else if (left || right)
                    (column, row) = (2 * variant + (left ? 0 : 1), top ? 3 : 4);
                else
                    (column, row) = (1 + variant, top ? 0 : 2);
            }
            else if (left || right)
                (column, row) = (left && right ? 5 : left ? 0 : 4, variant);
            else
                (column, row) = (1 + variant, 1);

            x = (short)(column * 18);
            y = (short)(row * 18);
        }

        private static bool Solid(int i, int j)
        {
            if (!WorldGen.InWorld(i, j, 0))
                return false;

            Tile tile = Main.tile[i, j];
            return tile.HasTile && !tile.IsActuated && Main.tileSolid[tile.TileType]
                && !Main.tileSolidTop[tile.TileType];
        }
    }
}
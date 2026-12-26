using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Tiles
{
    public class AshenGrassTile : ModTile
    {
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
            AddMapEntry(new Color(74, 84, 64));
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
}
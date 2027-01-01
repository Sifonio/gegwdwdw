using gegwdwdw.Content.Items.Placeable;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Tiles
{
    public class AshenSoilTile : AshenCaveTerrain
    {
        public override void SetDrawPositions(int i, int j, ref int width, ref int offsetY,
            ref int height, ref short tileFrameX, ref short tileFrameY)
        {
            AshenTerrainFrames.Check(i, j, ref tileFrameX, ref tileFrameY);
        }

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            Main.tileSolid[Type] = true;
            Main.tileMergeDirt[Type] = true;
            Main.tileBlockLight[Type] = true;

            // Чтобы блок красиво стыковался с пепельным камнем, травой и ванильным камнем
            int stoneType = ModContent.TileType<AshenStoneTile>();
            int grassType = ModContent.TileType<AshenGrassTile>();

            Main.tileMerge[Type][stoneType] = true;
            Main.tileMerge[stoneType][Type] = true;

            Main.tileMerge[Type][grassType] = true;
            Main.tileMerge[grassType][Type] = true;

            Main.tileMerge[Type][TileID.Stone] = true;
            Main.tileMerge[TileID.Stone][Type] = true;

            DustType = DustID.Ash; // Частицы пепла при ломании
            HitSound = SoundID.Dig;
            MineResist = 1f;

            AddMapEntry(new Color(95, 92, 88), ModContent.GetInstance<AshenSoilItem>().DisplayName); // Цвет на миникарте
        }
    }
}
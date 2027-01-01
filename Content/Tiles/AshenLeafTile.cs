using gegwdwdw.Content.Items.Placeable;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Tiles
{
    public class AshenLeafTile : ModTile
    {
        public override void SetStaticDefaults()
        {
            Main.tileSolid[Type] = true;
            Main.tileBlockLight[Type] = true;

            int woodType = ModContent.TileType<AshenWoodTile>();
            Main.tileMerge[Type][woodType] = true;
            Main.tileMerge[woodType][Type] = true;

            DustType = DustID.Grass;
            HitSound = SoundID.Grass;
            AddMapEntry(new Color(92, 94, 78), ModContent.GetInstance<AshenLeafItem>().DisplayName);
        }
    }
}
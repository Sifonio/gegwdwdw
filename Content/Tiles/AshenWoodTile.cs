using gegwdwdw.Content.Items.Placeable;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Tiles
{
    public class AshenWoodTile : ModTile
    {
        public override void SetStaticDefaults()
        {
            Main.tileSolid[Type] = true;
            Main.tileMergeDirt[Type] = true;
            Main.tileBlockLight[Type] = true;

            DustType = DustID.Ash;
            HitSound = SoundID.Dig;
            AddMapEntry(new Color(90, 80, 74), ModContent.GetInstance<AshenWoodItem>().DisplayName);
        }
    }
}
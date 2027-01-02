using gegwdwdw.Content.Items.Placeable;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Tiles
{
    public sealed class AshenBrickTile : ModTile
    {
        public override void SetStaticDefaults()
        {
            Main.tileSolid[Type] = true;
            Main.tileBlockLight[Type] = true;
            Main.tileBrick[Type] = true;
            DustType = DustID.Stone;
            HitSound = SoundID.Tink;

            AddMapEntry(new Color(78, 81, 88), ModContent.GetInstance<AshenBrickItem>().DisplayName);
        }
    }
}

using gegwdwdw.Content.Items.Placeable;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Walls
{
    public sealed class AshenBrickWall : ModWall
    {
        public override void SetStaticDefaults()
        {
            Main.wallHouse[Type] = true;
            DustType = DustID.Stone;
            AddMapEntry(new Color(44, 46, 51), ModContent.GetInstance<AshenBrickWallItem>().DisplayName);
        }
    }
}

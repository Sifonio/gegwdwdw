using gegwdwdw.Content.Items.Placeable;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using gegwdwdw.Content.Tiles;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Walls
{
    public class AshenStoneWall : ModWall
    {
        public override void PostDraw(int i, int j, SpriteBatch spriteBatch)
            => AshenCaveTerrain.DrawWallMoss(i, j, spriteBatch);

        public override void SetStaticDefaults()
        {
            Main.wallHouse[Type] = true;
            DustType = DustID.Stone;
            AddMapEntry(new Color(35, 36, 40), ModContent.GetInstance<AshenStoneWallItem>().DisplayName);
        }
    }
}
using gegwdwdw.Content.Items.Placeable;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using gegwdwdw.Content.Tiles;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Walls
{
    public class AshenSoilWall : ModWall
    {
        public override void PostDraw(int i, int j, SpriteBatch spriteBatch)
            => AshenCaveTerrain.DrawWallMoss(i, j, spriteBatch);

        public override void SetStaticDefaults()
        {
            Main.wallHouse[Type] = true; // Подходит для жилья НИПов
            DustType = DustID.Ash;
            AddMapEntry(new Color(55, 52, 49), ModContent.GetInstance<AshenSoilWallItem>().DisplayName);
        }
    }
}
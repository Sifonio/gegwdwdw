using Terraria;
using Terraria.ModLoader;
using gegwdwdw.Content.Tiles;

namespace gegwdwdw.Content.Items.Placeable
{
    public class AshenWoodItem : ModItem
    {
        public override void SetDefaults()
        {
            Item.DefaultToPlaceableTile(ModContent.TileType<AshenWoodTile>());
            Item.width = 16;
            Item.height = 16;
            Item.maxStack = Item.CommonMaxStack;
        }
    }
}
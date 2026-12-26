using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using gegwdwdw.Content.Tiles;

namespace gegwdwdw.Content.Items.Placeable
{
    public class AshenStoneItem : ModItem
    {
        public override void SetDefaults()
        {
            Item.DefaultToPlaceableTile(ModContent.TileType<AshenStoneTile>());
            Item.width = 16;
            Item.height = 16;
            Item.maxStack = Item.CommonMaxStack; // до 9999 в tModLoader 1.4.4
        }
    }
}
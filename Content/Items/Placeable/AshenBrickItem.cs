using gegwdwdw.Content.Tiles;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Items.Placeable
{
    public sealed class AshenBrickItem : ModItem
    {
        public override void SetStaticDefaults() => Item.ResearchUnlockCount = 100;

        public override void SetDefaults()
        {
            Item.DefaultToPlaceableTile(ModContent.TileType<AshenBrickTile>());
            Item.width = Item.height = 16;
            Item.maxStack = Item.CommonMaxStack;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient<AshenStoneItem>(2)
                .AddTile(TileID.Furnaces)
                .Register();

            CreateRecipe()
                .AddIngredient<AshenBrickWallItem>(4)
                .AddTile(TileID.WorkBenches)
                .Register();
        }
    }
}

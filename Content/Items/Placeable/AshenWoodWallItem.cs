using gegwdwdw.Content.Walls;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Items.Placeable
{
    public sealed class AshenWoodWallItem : ModItem
    {
        public override void SetDefaults()
        {
            Item.DefaultToPlaceableWall(ModContent.WallType<AshenWoodWall>());
            Item.width = 24;
            Item.height = 24;
        }

        public override void AddRecipes()
        {
            CreateRecipe(4)
                .AddIngredient<AshenWoodItem>()
                .AddTile(TileID.WorkBenches)
                .Register();
        }
    }
}

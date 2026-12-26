using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using gegwdwdw.Content.Walls;

namespace gegwdwdw.Content.Items.Placeable
{
    public class AshenSoilWallItem : ModItem
    {
        public override void SetDefaults()
        {
            Item.DefaultToPlaceableWall(ModContent.WallType<AshenSoilWall>());
            Item.width = 24;
            Item.height = 24;
        }

        public override void AddRecipes()
        {
            // 1 пепельная земля -> 4 стены на верстаке
            CreateRecipe(4)
                .AddIngredient<AshenSoilItem>()
                .AddTile(TileID.WorkBenches)
                .Register();
        }
    }
}
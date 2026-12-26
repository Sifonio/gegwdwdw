using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using gegwdwdw.Content.Walls;

namespace gegwdwdw.Content.Items.Placeable
{
    public class AshenStoneWallItem : ModItem
    {
        public override void SetDefaults()
        {
            Item.DefaultToPlaceableWall(ModContent.WallType<AshenStoneWall>());
            Item.width = 24;
            Item.height = 24;
        }

        public override void AddRecipes()
        {
            // 1 пепельный камень -> 4 стены на верстаке
            CreateRecipe(4)
                .AddIngredient<AshenStoneItem>()
                .AddTile(TileID.WorkBenches)
                .Register();
        }
    }
}
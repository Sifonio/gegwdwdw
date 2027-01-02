using gegwdwdw.Content.Walls;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Items.Placeable
{
    public sealed class AshenBrickWallItem : ModItem
    {
        public override void SetStaticDefaults() => Item.ResearchUnlockCount = 400;

        public override void SetDefaults()
        {
            Item.DefaultToPlaceableWall(ModContent.WallType<AshenBrickWall>());
            Item.width = Item.height = 24;
            Item.maxStack = Item.CommonMaxStack;
        }

        public override void AddRecipes()
        {
            CreateRecipe(4)
                .AddIngredient<AshenBrickItem>()
                .AddTile(TileID.WorkBenches)
                .Register();
        }
    }
}

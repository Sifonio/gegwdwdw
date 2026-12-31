using Terraria.ID;
using gegwdwdw.Content.Items.Materials;
using gegwdwdw.Content.Items.Placeable;
using gegwdwdw.Animation;
using gegwdwdw.Common;

namespace gegwdwdw.Content.Items.Weapons;

public sealed class DimSoulBlade : EchoWeapon
{
    public override WeaponKind Kind => WeaponKind.Sword;

    public override void SetDefaults() =>
        Configure(32, 32, damage: 39, ticks: 38, knockback: 4.5f, copper: 65);

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient<AshenWoodItem>(10)
            .AddIngredient<DeadSoul>(5)
            .AddRecipeGroup(RecipeGroupID.IronBar, 5)
            .AddTile(TileID.Anvils)
            .Register();
    }
}

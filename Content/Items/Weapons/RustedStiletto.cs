using Terraria.ID;
using gegwdwdw.Content.Items.Materials;
using gegwdwdw.Content.Items.Placeable;
using gegwdwdw.Animation;
using gegwdwdw.Common;

namespace gegwdwdw.Content.Items.Weapons;

public sealed class RustedStiletto : EchoWeapon
{
    public override WeaponKind Kind => WeaponKind.Dagger;

    public override void SetDefaults() =>
        Configure(26, 26, damage: 8, ticks: 19, knockback: 2f, copper: 35);

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient<AshenWoodItem>(5)
            .AddIngredient<DeadSoul>(3)
            .AddRecipeGroup(RecipeGroupID.IronBar, 3)
            .AddTile(TileID.Anvils)
            .Register();
    }
}

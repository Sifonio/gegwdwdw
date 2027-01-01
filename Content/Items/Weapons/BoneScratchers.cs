using Terraria.ID;
using gegwdwdw.Content.Items.Materials;
using gegwdwdw.Content.Items.Placeable;
using gegwdwdw.Animation;
using gegwdwdw.Common;

namespace gegwdwdw.Content.Items.Weapons;

public sealed class BoneScratchers : EchoWeapon
{
    public override WeaponKind Kind => WeaponKind.Claws;

    public override void SetDefaults() =>
        Configure(26, 42, damage: 20, ticks: 23, knockback: 2.8f, copper: 55);

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient<AshenWoodItem>(6)
            .AddIngredient<DeadSoul>(8)
            .AddRecipeGroup(RecipeGroupID.IronBar, 5)
            .AddTile(TileID.Anvils)
            .Register();
    }
}

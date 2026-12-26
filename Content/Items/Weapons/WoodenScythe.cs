using Terraria.ID;
using gegwdwdw.Animation;
using gegwdwdw.Common;

namespace gegwdwdw.Content.Items.Weapons;

public sealed class WoodenScythe : EchoWeapon
{
    public override WeaponKind Kind => WeaponKind.Scythe;

    public override void SetDefaults() =>
        Configure(44, 48, damage: 17, ticks: 26, knockback: 4.8f, copper: 120);

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddRecipeGroup(RecipeGroupID.Wood, 12)
            .AddRecipeGroup(RecipeGroupID.IronBar, 6)
            .AddTile(TileID.Anvils)
            .Register();
    }
}
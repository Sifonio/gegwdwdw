using Terraria.ID;
using Terraria.ModLoader;
using gegwdwdw.Animation;
using gegwdwdw.Common;

namespace gegwdwdw.Content.Items.Weapons;

public sealed class DimSoulBlade : EchoWeapon
{
    public override WeaponKind Kind => WeaponKind.Sword;

    public override void SetDefaults() =>
        Configure(32, 32, damage: 31, ticks: 38, knockback: 4.5f, copper: 65);

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddRecipeGroup(RecipeGroupID.Wood, 6)
            .AddTile(TileID.WorkBenches)
            .Register();
    }
}

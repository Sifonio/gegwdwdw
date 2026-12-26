using Terraria.ID;
using Terraria.ModLoader;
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
            .AddRecipeGroup(RecipeGroupID.Wood, 3)
            .AddTile(TileID.WorkBenches)
            .Register();
    }
}

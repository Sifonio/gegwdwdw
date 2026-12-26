using Terraria.ID;
using Terraria.ModLoader;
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
        var groups = ModContent.GetInstance<WeaponSystem>();
        CreateRecipe()
            .AddRecipeGroup(RecipeGroupID.Wood, 4)
            .AddTile(TileID.WorkBenches)
            .Register();
    }
}

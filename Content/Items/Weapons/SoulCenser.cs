using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Items.Weapons;

// У кусаригамы только один приём на ЛКМ. ПКМ остаётся свободной для взаимодействия с миром.
public sealed class SoulCenser : WraithWeapon
{
    public override void SetDefaults()
        => Setup<CenserCast>(32, ArmsBalance.CenserPower, ArmsBalance.CenserTicks, 3.5f);

    public override void AddRecipes()
    {
        CreateRecipe().AddIngredient(ItemID.GoldBar, 9).AddTile(TileID.Anvils).Register();
        CreateRecipe().AddIngredient(ItemID.PlatinumBar, 9).AddTile(TileID.Anvils).Register();
    }
}

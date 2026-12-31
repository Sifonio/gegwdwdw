using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Items.Weapons;

// Когда предмет просто выбран, сохраняем положение руки под призрачным рукавом.
public sealed class EchoSleeve : WraithWeapon
{
    // Альтернативное использование включаем только у рукава.
    public override bool AltFunctionUse(Player player) => true;

    public override void SetDefaults()
        => Setup<SleeveCast>(32, ArmsBalance.SleevePower, ArmsBalance.GripTicks, 2f);

    public override void HoldItem(Player player)
    {
        if (!SleeveLayer.AtRest(player)) return;
        player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full,
            SleeveLayer.RestAngle(player) - MathHelper.PiOver2);
    }
}

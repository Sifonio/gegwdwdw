using System;
using Terraria.ModLoader;

namespace gegwdwdw.Equinox;

// Блокировка полёта на время солнечной атаки. Не снимаем экипировку, не тратим её запас
// и не отбираем у игрока обычный прыжок, крюк, рывок или активный режим духа.
public sealed class SunSeal : ModPlayer
{
    private bool sealedWings;
    private float reserve;
    public override void OnEnterWorld() => sealedWings = false;
    public override void UpdateDead() => sealedWings = false;

    public override void PostUpdateMiscEffects()
    {
        if (!Aster.SunAt(Player))
        {
            if (sealedWings && Player.wingsLogic > 0)
                Player.wingTime = Math.Min(Player.wingTimeMax, Math.Max(reserve, Player.wingTime));
            sealedWings = false;
            return;
        }
        if (!sealedWings) reserve = Player.wingTime;
        sealedWings = true;
        Ground();
    }
    // Повторная проверка перед расчётом скорости закрывает бесконечный полёт
    // и восстановление запаса от аксессуаров в том же тике.
    public override void PostUpdateRunSpeeds()
    {
        if (sealedWings) Ground();
    }
    private void Ground()
    {
        Player.empressBrooch = false;
        Player.wingsLogic = Player.wingTimeMax = 0;
        Player.wingTime = 0;
        Player.noFallDmg = true;
        Player.fallStart = Player.fallStart2 = (int)(Player.position.Y / 16);
    }
}

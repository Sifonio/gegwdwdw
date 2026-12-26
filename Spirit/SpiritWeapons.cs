using System;
using Terraria;
using Terraria.ModLoader;

namespace gegwdwdw;

// GlobalItem позволяет подключить класс, не заменяя файлы оружия, над которыми работает команда.
public sealed class SpiritWeapons : GlobalItem
{
    // Проверяем владельца предмета. Учитываем и старую отдельную сборку PaleEchoWeapons.
    // На другие моды и ванильные предметы Terraria это правило не распространяется.
    internal static bool OwnsWeapon(Mod owner, Mod current)
        => owner != null && (owner == current || owner.Name == "PaleEchoWeapons");

    // Метод вызывается после SetDefaults самого предмета. К этому моменту уже задан его урон.
    public override void SetDefaults(Item item)
    {
        if (!OwnsWeapon(item.ModItem?.Mod, Mod)) return;

        // Не меняем тип урона у брони, аксессуаров, боеприпасов и инструментов.
        if (item.damage <= 0 || item.accessory || item.ammo > 0
            || item.headSlot >= 0 || item.bodySlot >= 0 || item.legSlot >= 0
            || item.pick > 0 || item.axe > 0 || item.hammer > 0) return;

        // Сюда попадают DimSoulBlade, BoneScratchers, RustedStiletto и новые боевые предметы.
        // Величина урона, темп, рецепты и номер удара в серии остаются прежними.
        item.DamageType = Spirit.Instance;
    }

    // На стартовом оружии 7% дают меньше единицы. В обычном расчёте Terraria
    // дробная часть отбрасывается. Для полного сета округляем до ближайшего целого.
    public override void ModifyWeaponDamage(Item item, Player player, ref StatModifier damage)
    {
        if (item.DamageType != Spirit.Instance || !player.GetModPlayer<SpiritSetPlayer>().FullSet)
            return;

        // 12 × 1,07 = 12,84, то есть 13. Сам бонус уже учтён в damage.
        // Добавляем лишь разность округления. Второй раз умножать на 1,07 нельзя.
        float exact = damage.ApplyTo(item.damage);
        damage.Flat += MathF.Round(exact, MidpointRounding.AwayFromZero) - exact;
    }
}

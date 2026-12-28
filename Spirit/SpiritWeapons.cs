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

    // На дешёвом оружии игра отбрасывает доли единицы. Если суммарная прибавка от
    // аксессуаров положительна, показываем и наносим минимум на единицу больше.
    // Гарантия общая для всех процентных бонусов, а не отдельная для каждого слота.
    public override void ModifyWeaponDamage(Item item, Player player, ref StatModifier damage)
    {
        if (item.DamageType != Spirit.Instance || item.damage <= 0) return;
        bool armor = player.GetModPlayer<SpiritSetPlayer>().FullSet;
        float relics = player.GetModPlayer<RelicPlayer>().WeaponBonus;
        if (!armor && relics <= 0) return;

        float exact = damage.ApplyTo(item.damage);
        float rounded = MathF.Round(exact, MidpointRounding.AwayFromZero);
        if (relics > 0)
        {
            // Для сравнения вычитаем только наши проценты из копии. Плоская прибавка
            // коры, перековка, полный комплект и чужие модификаторы остаются в обеих величинах.
            StatModifier without = damage;
            without -= relics;
            float basis = without.ApplyTo(item.damage);
            float previous = armor ? MathF.Round(basis, MidpointRounding.AwayFromZero) : MathF.Floor(basis + .00001f);
            if (exact > basis && basis > 0) rounded = MathF.Max(rounded, previous + 1);
        }
        // Меняем только остаток. EchoWeapon.Shoot получает готовое число напрямую.
        damage.Flat += rounded - exact;
    }
}

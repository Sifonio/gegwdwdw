using Terraria;
using Terraria.ModLoader;

namespace gegwdwdw;

// В текущем оружии за столкновение с противником отвечает EchoStrike.
// У него есть собственный DamageType, который нужно согласовать с предметом.
public sealed class SpiritProjectiles : GlobalProjectile
{
    public override void SetDefaults(Projectile projectile)
    {
        // Пропускаем ванильные и чужие снаряды, даже если у них совпадает имя.
        ModProjectile source = projectile.ModProjectile;
        if (source == null || !SpiritWeapons.OwnsWeapon(source.Mod, Mod)) return;

        // Не меняем вражеские атаки и декоративные эффекты.
        if (!projectile.friendly || projectile.hostile) return;

        // EchoStrike обслуживает все три оружия. У других боевых снарядов
        // признаком атаки служит уже назначенный класс урона.
        if (source.Name == "EchoStrike" || projectile.DamageType != DamageClass.Default)
            projectile.DamageType = Spirit.Instance;

        // Величина урона приходит из EchoWeapon.Shoot с уже учтённым бонусом.
        // Здесь не меняем damage, AI, анимацию и число попаданий.
    }
}

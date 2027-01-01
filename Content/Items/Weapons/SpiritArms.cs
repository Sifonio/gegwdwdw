using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Items.Weapons;

// Баланс обоих оружий. 60 тиков = 1 секунда, 16 пикселей = 1 блок.
// Время здесь базовое. Бонусы скорости учитываются при запуске обычной атаки.
internal static class ArmsBalance
{
    // Оковы Призрака. Сам замах, провис цепи и следы настраиваются в CenserCast.cs.
    internal const int CenserPower = 25;       // Урон одного попадания.
    internal const int CenserTicks = 23;       // Тиков на оборот после разгона. Больше = медленнее.
    internal const int SpinRadius = 6 * 16;    // От кисти до острия, включая сам кинжал.

    // Призрачная Рана, ЛКМ. Размер ладоней и зоны удара задаёт GraspScale в WraithArt.cs.
    internal const int SleevePower = 25;       // Урон хватки, от него также считается урон луча.
    internal const int GripTicks = 23;         // Интервал между вызовами ладоней.
    internal const int GripReach = 12 * 16;    // Дальность до центра хватки. Края ладоней могут выступать дальше.
    internal const int GripLife = 18;          // Вся анимация ладоней, включая раскрытие после удара.

    // Призрачная Рана, ПКМ. SleeveCast.cs использует ChargeTicks и для анимации, и для выстрела.
    internal const int ChargeTicks = 51;       // Удержание до выстрела, 51 / 60 = 0,85 секунды.
    internal const int BeamTicks = 18;         // Сколько тиков луч наносит урон.
    internal const int Recovery = 9;           // Время возврата руки в исходное положение.
    internal const int PulseInterval = 6;      // Пауза между попаданиями по одной цели.
    internal const int BurstRadius = 3 * 16;   // Радиус всплеска в конце луча.
    internal const int BeamReach = 20 * 16;    // Максимальная дальность луча от игрока.
    internal const float BeamWidth = 10f;      // Полная толщина луча в пикселях.
    internal const float PulseDamage = 1.28f;  // Множитель урона одного импульса.
}

// Внутренние имена прежние, чтобы оружие сохранилось у персонажей после обновления.
// ЛКМ рукава чередует наклон призрачных ладоней. У цепи одна непрерывная атака.
public abstract class WraithWeapon : ModItem
{
    private bool reverse; // Наклон следующей пары ладоней меняется после каждого нажатия ЛКМ.
    public override string Texture => $"{Mod.Name}/Content/Items/Weapons/{Name}";

    // Пока удерживаемая атака активна, у игрока не появится второй экземпляр.
    public override bool CanUseItem(Player player) => player.ownedProjectileCounts[Item.shoot] == 0;

    // SoulCenser и EchoSleeve передают сюда свой тип снаряда, урон, темп и отбрасывание.
    protected void Setup<T>(int size, int power, int ticks, float knockback) where T : ModProjectile
    {
        Item.width = Item.height = size;
        Item.damage = power;
        Item.DamageType = Spirit.Instance;
        Item.knockBack = knockback;
        Item.useStyle = ItemUseStyleID.Shoot;
        // Разрешаем поворот даже при повторной атаке с зажатой кнопкой.
        Item.useTurn = true;
        // Рисунок и попадания полностью контролирует снаряд. У самого предмета удара нет.
        Item.noUseGraphic = Item.noMelee = true;
        Item.useTime = Item.useAnimation = ticks;
        // У цепи одна непрерывная раскрутка. Рукав при удержании ЛКМ повторяет хватку.
        Item.channel = this is SoulCenser;
        Item.autoReuse = !Item.channel;
        Item.shoot = ModContent.ProjectileType<T>();
        Item.shootSpeed = 1f;
        Item.rare = ItemRarityID.Green;
        Item.value = Item.sellPrice(silver: 60);
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        // Сервер и другие клиенты получают готовую атаку, а не создают собственную.
        if (player.whoAmI != Main.myPlayer) return false;
        // Сразу берём сторону текущего нажатия. При быстрой смене направления
        // у переданной игрой скорости ещё может быть знак предыдущего взмаха.
        Vector2 fallback = velocity.SafeNormalize(Vector2.UnitX * player.direction);
        Vector2 aim = (Main.MouseWorld - player.MountedCenter).SafeNormalize(fallback);
        if (aim.X != 0f) player.ChangeDir(aim.X < 0f ? -1 : 1);
        // В itemAnimationMax уже учтена скорость атаки персонажа.
        int ticks = Math.Clamp(player.itemAnimationMax > 0 ? player.itemAnimationMax : Item.useAnimation, 10, 120);
        // Для рукава 0 и 1 задают наклон хватки, 2 запускает заряд ПКМ.
        // У цепи 0 и 1 задают начальное направление вращения. Во время оборота
        // персонаж может развернуться, не меняя направление уже раскрученной цепи.
        bool alt = this is EchoSleeve && player.altFunctionUse == 2;
        int move = alt ? 2 : (reverse ? 1 : 0);
        if (this is SoulCenser) move = aim.X < 0f ? 1 : 0;
        else if (!alt) reverse = !reverse;
        // Для луча это урон одного импульса. В фазе накопления попадания выключены.
        if (alt) damage = Math.Max(1, (int)MathF.Round(damage * ArmsBalance.PulseDamage));
        // HeldSpirit читает из ai[0..2] номер приёма, длительность и возраст текущей фазы.
        Projectile.NewProjectile(source, player.MountedCenter, aim, type, damage, knockback,
            player.whoAmI, move, ticks, 0f);
        return false;
    }

    // Короткое управление видно сразу. Под Shift показываем подробности именно этого оружия.
    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        if (Main.dedServ) return;
        bool shift = Main.keyState.IsKeyDown(Keys.LeftShift) || Main.keyState.IsKeyDown(Keys.RightShift);
        string key = shift ? Name : "Hint";
        // Порядок подстановок в Localization/*.hjson совпадает с аргументами ниже.
        // {0} — заряд в секундах, {1}–{4} — радиусы и дальности в блоках.
        string info = Language.GetTextValue($"Mods.{Mod.Name}.WraithInfo.{key}",
            ArmsBalance.ChargeTicks / 60m, ArmsBalance.BurstRadius / 16,
            ArmsBalance.SpinRadius / 16, ArmsBalance.GripReach / 16, ArmsBalance.BeamReach / 16);
        tooltips.Add(new TooltipLine(Mod, "WraithInfo", info)
        {
            OverrideColor = shift ? new Color(184, 209, 240) : new Color(189, 181, 232)
        });
    }
}

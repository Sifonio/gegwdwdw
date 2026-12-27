using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using gegwdwdw.Content.Items.Materials;

namespace gegwdwdw.SlimeArms;

// Три предмета используют один способ прицеливания. Шаг серии хранится у экземпляра
// оружия, поэтому другой игрок и даже вторая копия предмета не сбивают чередование.
public abstract class SlimeWeapon : ModItem
{
    internal abstract SlimeStats Stats { get; }
    private int nextStep;
    private ulong comboUntil; // Для рапиры после паузы начинаем с первого разреза.

    // Размеры соответствуют PNG. Клинок и дух рисуются управляемым снарядом.
    protected void Configure(int width, int height)
    {
        Item.width = width;
        Item.height = height;
        Item.damage = Stats.Damage;
        Item.knockBack = Stats.Push;
        Item.DamageType = Spirit.Instance;
        Item.useTime = Item.useAnimation = Stats.Ticks;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.noUseGraphic = Item.noMelee = true; // Второго удара от стандартной анимации нет.
        // Клинки повторяют взмахи, а сферу удерживает один снаряд до отпускания.
        Item.channel = this is DevouringClot;
        Item.autoReuse = !Item.channel;
        Item.rare = ItemRarityID.Blue;
        Item.value = Item.sellPrice(silver: SlimeTuning.SellSilver);
        Item.shoot = Item.channel ? ModContent.ProjectileType<HeldClot>()
            : ModContent.ProjectileType<SlimeStrike>();
        Item.shootSpeed = 1f; // Передаём единичный вектор, а не скорость движения руки.
    }

    public override void AddRecipes()
    {
        // Два рецепта на обычной наковальне. Достаточно металла своего мира.
        foreach (int metal in new[] { ItemID.CrimtaneBar, ItemID.DemoniteBar })
            CreateRecipe().AddIngredient(metal, Stats.Bars)
                .AddIngredient(ModContent.ItemType<SpiritSlime>(), Stats.Slime)
                .AddTile(TileID.Anvils).Register();
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        // Только владелец создаёт атаку. Остальные получают её через штатные поля ai.
        if (player.whoAmI != Main.myPlayer) return false;
        Vector2 aim = velocity.SafeNormalize(Vector2.UnitX * player.direction);
        int facing = MathF.Abs(aim.X) < .001f ? player.direction : Math.Sign(aim.X);
        int ticks = Math.Clamp(player.itemAnimationMax > 0 ? player.itemAnimationMax : Item.useAnimation, 6, 180);

        // Кинжал чередует 0/1, рапира проходит 5/6/7. Сгусток ведёт время сам с нуля.
        int move = 0;
        if (this is WindRend)
        {
            move = nextStep;
            nextStep ^= 1;
        }
        else if (this is SpiritRapier)
        {
            if (Main.GameUpdateCount > comboUntil) nextStep = 0;
            move = 5 + nextStep;
            nextStep = (nextStep + 1) % 3;
            comboUntil = Main.GameUpdateCount + (ulong)(ticks + SlimeTuning.ComboPause);
        }
        Projectile.NewProjectile(source, player.MountedCenter, aim, type, damage, knockback,
            player.whoAmI, move, ticks, facing);
        return false;
    }
}

// Имена этих классов совпадают с PNG и ключами в Localization.
public sealed class WindRend : SlimeWeapon
{
    internal override SlimeStats Stats => SlimeTuning.Knife;
    public override void SetDefaults() => Configure(32, 36);
}

public sealed class DevouringClot : SlimeWeapon
{
    internal override SlimeStats Stats => SlimeTuning.Clot;
    public override void SetDefaults() => Configure(32, 28);

    // Даже при бонусах к автоповтору вторую копию духа создать нельзя.
    public override bool CanUseItem(Player player)
        => player.ownedProjectileCounts[ModContent.ProjectileType<HeldClot>()] == 0;
}

public sealed class SpiritRapier : SlimeWeapon
{
    internal override SlimeStats Stats => SlimeTuning.Rapier;

    // Оба перевода получают секунды и проценты из SlimeTuning. После
    // пересборки числа в подсказке обновятся вместе с характеристиками.
    private static LocalizedText rapierTooltip;
    public override LocalizedText Tooltip => rapierTooltip ??= base.Tooltip.WithFormatArgs(
        SlimeTuning.ReduceTicks / 60m, SlimeTuning.RapierLifeSteal * 100m);

    public override void SetDefaults() => Configure(44, 46);
}

using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Items.Weapons;

// Одна и та же манжета закрывает обычную кисть в покое и в бою.
// Кадры по порядку — покой, раскрытие, захват, кулак, разряд и указующий жест.
public sealed class SleeveLayer : PlayerDrawLayer
{
    public override Position GetDefaultPosition()
        => new Between(PlayerDrawLayers.ArmOverItem, PlayerDrawLayers.HandOnAcc);

    internal static bool AtRest(Player p)
        => !p.dead && !p.ghost && !p.noItems && !p.CCed && p.itemAnimation == 0
            && p.HeldItem.type == ModContent.ItemType<EchoSleeve>();

    internal static float RestAngle(Player p)
    {
        float breath = MathF.Sin((float)(Main.GameUpdateCount % 120) * MathHelper.TwoPi / 120f);
        return new Vector2(p.direction, p.gravDir * (.54f + .085f * breath)).ToRotation();
    }

    protected override void Draw(ref PlayerDrawSet d)
    {
        Player p = d.drawPlayer;
        if (d.headOnlyRender || d.hideEntirePlayer || d.isSleeping || d.shadow != 0f || p.dead
            || p.ghost || p.HeldItem.type != ModContent.ItemType<EchoSleeve>()) return;
        float angle;
        Vector2 hand;
        int pose;
        // Используем снаряд только своего игрока. Его координаты заданы в мире.
        if ((uint)p.heldProj < Main.maxProjectiles && Main.projectile[p.heldProj].active
            && Main.projectile[p.heldProj].owner == p.whoAmI
            && Main.projectile[p.heldProj].ModProjectile is SleeveCast cast)
        {
            angle = cast.ArmAngle;
            hand = cast.Hand;
            pose = cast.Pose;
        }
        else
        {
            if (!AtRest(p)) return;
            angle = RestAngle(p);
            hand = p.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, angle - MathHelper.PiOver2);
            pose = 0;
        }

        // Целые экранные координаты и двукратный масштаб сохраняют крупную сетку.
        // Смещение d.Position учитывает движение по ступеням и окно персонажа.
        Vector2 pos = (hand + (d.Position - p.position) - Main.screenPosition).Floor();
        SpriteEffects flip = p.direction * p.gravDir < 0f ? SpriteEffects.FlipVertically : SpriteEffects.None;
        Rectangle source = new Rectangle(0, pose * WraithArt.SleeveHeight, WraithArt.SleeveWidth, WraithArt.SleeveHeight);
        d.DrawDataCache.Add(new DrawData(WraithArt.Sleeve, pos, source, Color.White, angle,
            WraithArt.Wrist, WraithArt.SleeveScale, flip, 0));
    }
}

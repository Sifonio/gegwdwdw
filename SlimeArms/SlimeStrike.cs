using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using static gegwdwdw.SlimeArms.SlimeTuning;
using static gegwdwdw.SlimeArms.SlimeMotion;

namespace gegwdwdw.SlimeArms;

// Общий снаряд только для клинков. Сгусток удерживается отдельно в HeldClot.
public sealed class SlimeStrike : ModProjectile
{
    public override string Texture => $"{Mod.Name}/SlimeArms/WindRend";
    internal int Move => (int)Projectile.ai[0];
    internal bool IsRapier => Move >= 5 && Move <= 7;
    private int Ticks => Math.Clamp((int)Projectile.ai[1], 6, 180);
    private int Side => Projectile.ai[2] < 0f ? -1 : 1;
    private Vector2 Axis => Projectile.velocity.SafeNormalize(Vector2.UnitX * Side);
    private int age, sent;
    private float t;
    private Vector2 hand, tip, previousHand, previousTip;
    private bool sounded;
    // Отдельная отметка для каждой цели в каждом взмахе рапиры.
    internal bool[] Credited;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 16;
        Projectile.aiStyle = -1;
        Projectile.friendly = true;
        Projectile.DamageType = Spirit.Instance;
        Projectile.hide = true; // Рисование в слое удерживаемого оружия.
        Projectile.penetrate = -1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1; // Каждая цель получает один удар за взмах.
        Projectile.ownerHitCheck = true;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = 181;
    }

    public override bool ShouldUpdatePosition() => false;

    public override void AI()
    {
        if ((uint)Projectile.owner >= Main.maxPlayers || (!IsRapier && Move != 0 && Move != 1) || age >= Ticks)
        {
            Projectile.Kill();
            return;
        }

        Player p = Main.player[Projectile.owner];
        int weapon = IsRapier ? ModContent.ItemType<SpiritRapier>() : ModContent.ItemType<WindRend>();
        if (!p.active || p.dead || p.noItems || p.CCed || (p.whoAmI == Main.myPlayer && p.HeldItem.type != weapon))
        {
            Projectile.Kill();
            return;
        }

        age++;
        t = (age - .5f) / Ticks;
        Projectile.timeLeft = Ticks - age + 1;
        p.ChangeDir(Side);
        p.heldProj = Projectile.whoAmI;
        Projectile.direction = Projectile.spriteDirection = Side;
        Projectile.Center = p.MountedCenter;
        previousTip = tip;
        previousHand = hand;

        if (IsRapier)
        {
            // Все три движения рапиры используют один угол для руки и урона.
            float angle = Axis.ToRotation() + RapierAngle(Move, t, Side);
            var stretch = Power(t) > .3f ? Player.CompositeArmStretchAmount.Full
                : Player.CompositeArmStretchAmount.ThreeQuarters;
            float arm = angle - MathHelper.PiOver2;
            p.SetCompositeArmFront(true, stretch, arm);
            hand = p.GetFrontHandPosition(stretch, arm);
            // Учитываем и вынос руки. Острие описывает ту же дугу в 1,5 раза
            // дальше от героя, а рукоять остаётся в ладони при любой позе.
            Vector2 baseTip = hand + angle.ToRotationVector2() * RapierLength;
            tip = Projectile.Center + (baseTip - Projectile.Center) * RapierReachScale;
        }
        else
        {
            // След, клинок и зона урона описывают один овал перед игроком.
            // Курсор задаёт направление полёта трёх вихрей независимо от среза.
            float u = SweepX(Move, t);
            hand = KnifeGrip(Projectile.Center, u, Side);
            tip = KnifeTip(Projectile.Center, u, Side, Move);
            var stretch = u < .38f ? Player.CompositeArmStretchAmount.ThreeQuarters
                : Player.CompositeArmStretchAmount.Full;
            p.SetCompositeArmFront(true, stretch, (hand - Projectile.Center).ToRotation() - MathHelper.PiOver2);
            if (Projectile.owner == Main.myPlayer) FireRifts();
        }
        if (age == 1)
        {
            previousHand = hand;
            previousTip = tip;
        }

        // Одна звуковая атака на движение руки, без дополнительных звуков от очереди.
        if (!Main.dedServ)
        {
            Lighting.AddLight(tip, new Vector3(.06f, .52f, .39f) * (.25f + Power(t) * .75f));
            if (!sounded && t >= .17f)
            {
                sounded = true;
                var sound = Move == 7 ? SoundID.Item20 : IsRapier ? SoundID.Item7 : SoundID.Item1;
                SoundEngine.PlaySound(sound with { Volume = .55f, Pitch = .14f }, hand);
            }
        }
    }

    private void FireRifts()
    {
        // Один и тот же порог не срабатывает дважды. При ускорении отыгрываем
        // даже те пороги, что пришлись на один тик.
        while (sent < RiftCount && t >= ShotTime(sent))
        {
            int power = Math.Max(1, (int)MathF.Round(Projectile.damage * RiftDamage));
            int spin = (Move == 0 ? 1 : -1) * Side * (sent % 2 == 0 ? 1 : -1);
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center,
                Axis * RiftSpeed, ModContent.ProjectileType<AirFissure>(), power,
                Projectile.knockBack * .4f, Projectile.owner, spin);
            sent++;
        }
    }

    public override bool? CanDamage() => age > 0 && Live(Move, t) ? null : false;

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (age == 0 || !Live(Move, t)) return false;
        // Проверяем движение всей режущей кромки, а не только кончик.
        // Перенос игрока на большое расстояние не должен оставить след урона.
        // На длинной дуге чаще проверяем промежуточные положения клинка,
        // чтобы при быстром взмахе между ними не появились пропуски.
        int samples = IsRapier ? (int)MathF.Ceiling(6f * RapierReachScale) : 6;
        if (Vector2.DistanceSquared(hand, previousHand) > 48f * 48f) samples = 1;
        float width = IsRapier ? RapierWidth : KnifeWidth;
        for (int i = 0; i < samples; i++)
        {
            float u = i / (float)samples;
            Vector2 a = Vector2.Lerp(hand, previousHand, u);
            Vector2 b = Vector2.Lerp(tip, previousTip, u);
            // При рывке прошлые координаты могут оказаться за спиной.
            // Поэтому кинжал проверяем в системе координат текущего кадра.
            if (!IsRapier)
            {
                float progress = SweepX(Move, t - u / Ticks);
                a = KnifeGrip(Projectile.Center, progress, Side);
                b = KnifeTip(Projectile.Center, progress, Side, Move);
            }
            float hit = 0f;
            if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
                a, b, width, ref hit)) return true;
        }
        return false;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        // Учитываем реальный урон клинка у владельца. Копии и чужие удары не лечат.
        if (IsRapier && damageDone > 0 && Projectile.owner == Main.myPlayer)
            RapierHit.Notify(this, target, damageDone);
        if (!Main.dedServ) SlimeArt.Sparks(target.Hitbox.ClosestPointInRect(tip), Axis, 5);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (age > 0 && !Main.dedServ)
            SlimeArt.Draw(Move, t, Side, Axis, Projectile.Center, hand, tip, lightColor);
        return false;
    }
}

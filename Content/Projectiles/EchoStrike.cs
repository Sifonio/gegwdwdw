using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using gegwdwdw.Common;
using gegwdwdw.Animation;

namespace gegwdwdw.Content.Projectiles;

// Один управляемый клинок на использование. Значения ai передаются стандартной сетью Terraria.
// ai[0] = вид оружия * 3 + шаг серии, ai[1] = длительность, ai[2] = сторона игрока.
public sealed class EchoStrike : ModProjectile
{
    public override string Texture => $"{Mod.Name}/Content/Items/Weapons/DimSoulBlade";
    private WeaponKind Kind => (WeaponKind)((int)Projectile.ai[0] / 3); // Делим на 3 (кол-во шагов в комбо), а не на кол-во оружий
    private int Stage => (int)Projectile.ai[0] % 3;
    private int Duration => Math.Clamp((int)Projectile.ai[1], 6, 180);
    private int Side => Projectile.ai[2] < 0 ? -1 : 1;
    private float Progress => Motion.Sat((Projectile.localAI[0] - .5f) / Duration);
    private Vector2 Axis => Projectile.velocity.SafeNormalize(new Vector2(Side, 0));
    private int lastWindow = -1;
    private Vector2 handOffset;
    private bool ready;
    private GameCanvas canvas;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 16;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.penetrate = -1;П
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.ownerHitCheck = true;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.hide = true;
        Projectile.timeLeft = 185;
        Projectile.aiStyle = -1;
    }

    public override bool ShouldUpdatePosition() => false;

    private Vector2 World(Vector2 point)
    {
        Vector2 a = Axis;
        return a * point.X + new Vector2(-a.Y, a.X) * (Side * point.Y);
    }

    public override void AI()
    {
        // 12f = 4 оружия * 3 удара в серии (если добавишь 5-е оружие, поменяй на 15f)
        if ((uint)Projectile.owner >= Main.maxPlayers || !(Projectile.ai[0] >= 0f && Projectile.ai[0] < 12f))
        {
            Projectile.Kill();
            return;
        }
        Player p = Main.player[Projectile.owner];
        if (!p.active || p.dead || p.noItems || p.CCed || Projectile.localAI[0] >= Duration
            || (p.whoAmI == Main.myPlayer && p.HeldItem.type != ModContent.GetInstance<WeaponSystem>().Id(Kind)))
        {
            Projectile.Kill();
            return;
        }

        Projectile.localAI[0]++;
        Projectile.timeLeft = Duration - (int)Projectile.localAI[0] + 1;
        float t = Progress;
        Pose pose = Motion.At(Kind, Stage, t);
        p.ChangeDir(Side);
        Projectile.direction = Projectile.spriteDirection = Side;
        p.heldProj = Projectile.whoAmI;
        Projectile.Center = p.MountedCenter;
        Projectile.rotation = Axis.ToRotation() + Side * pose.Angle;
        var stretch = pose.Hand.LengthSquared() < 135f
            ? Player.CompositeArmStretchAmount.ThreeQuarters : Player.CompositeArmStretchAmount.Full;
        float rotation = Axis.ToRotation() + Side * pose.Arm - MathHelper.PiOver2;
        p.SetCompositeArmFront(true, stretch, rotation);
        Vector2 hand = p.GetFrontHandPosition(stretch, rotation);
        handOffset = hand - Projectile.Center - World(pose.Hand);
        ready = true;

        int window = Motion.Window(Kind, Stage, t);
        if (window >= 0 && lastWindow != window)
        {
            // Отдельные попадания разрешены лишь в новой фазе добивающего приёма.
            if (lastWindow >= 0)
                Array.Clear(Projectile.localNPCImmunity, 0, Projectile.localNPCImmunity.Length);
            lastWindow = window;
            if (!Main.dedServ)
            {
                var sound = Kind switch
                {
                    WeaponKind.Sword => SoundID.Item1,
                    WeaponKind.Claws => SoundID.Item71,
                    WeaponKind.Scythe => SoundID.Item71,
                    _ => SoundID.Item7
                };
                SoundEngine.PlaySound(sound with { Volume = .54f, Pitch = Stage == 2 ? -.15f + .12f * window : .05f * Stage }, hand);
            }
        }

        if (!Main.dedServ)
        {
            Vector2 tip = Projectile.Center + handOffset + World(pose.Tip);
            float strength = window < 0 ? .13f : Stage == 2 ? .62f : .38f;
            Vector3 hue = Kind switch
            {
                WeaponKind.Dagger => new Vector3(1f, .42f, .19f),
                WeaponKind.Scythe => new Vector3(.55f, .62f, .7f),
                _ => new Vector3(.19f, .8f, 1f)
            };
            Lighting.AddLight(tip, hue * strength);
        }
    }

    public override bool? CanDamage() =>
        ready && Motion.Window(Kind, Stage, Progress) >= 0 ? null : false;

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        float t = Progress;
        int window = Motion.Window(Kind, Stage, t);
        if (!ready || window < 0) return false;

        // Промежуточные положения закрывают зазоры между быстрыми взмахами.
        int samples = Kind == WeaponKind.Dagger ? 3 : (Stage == 2 ? 10 : 5);
        for (int j = 0; j <= samples; ++j)
        {
            float time = t - j / (float)(samples * Duration);
            if (Motion.Window(Kind, Stage, time) != window) break;
            Pose pose = Motion.At(Kind, Stage, time);
            Vector2 basePoint = Projectile.Center + handOffset;
            Vector2 from = basePoint + World(pose.Hand) * .32f;
            Vector2 to = basePoint + World(pose.Tip + Motion.Unit(pose.Angle) * (Stage == 2 ? 6f : 3f));
            float width = Kind switch
            {
                WeaponKind.Claws => 17f,
                WeaponKind.Scythe => 15f,
                WeaponKind.Sword => 11f,
                _ => 7f
            };
            float hit = 0f;
            if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), from, to, width, ref hit))
                return true;
        }
        return false;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Main.dedServ) return;
        Vector2 origin = target.Hitbox.ClosestPointInRect(Projectile.Center + handOffset + World(Motion.At(Kind, Stage, Progress).Tip));
        int count = Stage == 2 ? 10 : 5;
        for (int i = 0; i < count; ++i)
        {
            Vector2 velocity = Axis.RotatedByRandom(1.3f) * Main.rand.NextFloat(1.3f, 4.1f);
            Color tint = Kind == WeaponKind.Scythe
                ? (i % 3 == 0 ? new Color(255, 230, 177) : new Color(195, 212, 226))
                : (i % 3 == 0 || Kind == WeaponKind.Dagger) ? new Color(255, 154, 87) : new Color(104, 238, 255);
            Dust d = Dust.NewDustPerfect(origin, DustID.TintableDustLighted, velocity, 50, tint, .95f);
            d.noGravity = true;
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!ready || Main.dedServ) return false;
        canvas ??= new GameCanvas();
        canvas.Begin(Kind, Projectile.Center + handOffset + new Vector2(0, Projectile.gfxOffY) - Main.screenPosition,
            Axis, Side, lightColor);
        Art.Draw(canvas, Kind, Stage, Progress);
        return false;
    }
}
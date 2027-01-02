using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using static gegwdwdw.Equinox.Pattern;

namespace gegwdwdw.Equinox;

// Знак ai[0] задаёт цвет и направление поворота, модуль — вид атаки.
// ai[1] — возраст. ai[2] — слот конкретного Астера, которому принадлежит удар.
internal enum Form { Lance = 1, Feather, Curtain, SunRay, Beam, Blade, Cross, GrandCross, FanCore, Petal, Loom, Corona }

public sealed partial class AstralStrike : ModProjectile
{
    internal Form Kind => (Form)Math.Abs((int)Projectile.ai[0]);
    internal int Sign => Projectile.ai[0] < 0 ? -1 : 1;
    internal int Age => (int)Projectile.ai[1];
    private bool Shard => Kind is Form.Petal or Form.Loom or Form.Corona;
    private bool Flying => Kind is Form.Lance or Form.Feather or Form.FanCore;
    private bool IsCross => Kind is Form.Cross or Form.GrandCross;
    private Aster Parent => Aster.Find((int)Projectile.ai[2]);
    public override string Texture => $"{Mod.Name}/Equinox/Art/Crux";
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 2700;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 16;
        Projectile.aiStyle = -1;
        Projectile.hostile = true;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 240;
        CooldownSlot = ImmunityCooldownID.Bosses;
    }

    // Направление хранится в velocity. Двигаем острие только после предупреждения.
    public override bool ShouldUpdatePosition() => false;
    internal int Warning => Kind switch
    {
        Form.Petal => 16, Form.Loom => 21, Form.Corona => 22,
        Form.Lance => LanceWarn, Form.Feather or Form.FanCore => FeatherWarn, Form.Blade => 0,
        Form.Curtain => 41, Form.Beam => BeamWarn, Form.SunRay => 44,
        Form.GrandCross => 40, _ => 36
    };
    internal int Live => Kind switch
    {
        Form.Petal => 92, Form.Loom => 117, Form.Corona => 88,
        Form.Lance => 65, Form.Feather or Form.FanCore => 78, Form.Blade => Brake - Launch,
        Form.Beam => BeamLife, Form.Curtain => 15, Form.SunRay => 16, _ => 13
    };
    private int Elapsed => Age - 1 - Warning;
    private float Speed => Kind == Form.Lance ? LanceSpeed : FeatherSpeed;
    private bool Active => Elapsed >= 0 && Elapsed < Live;
    private Vector2 Axis => Axis0.RotatedBy(
        Kind == Form.Beam ? Sign * Sweep * Ease(0, Live - 1, Elapsed) : 0f);
    private float Width => Kind switch
    {
        Form.Petal or Form.Loom or Form.Corona => 12,
        Form.Lance => 14, Form.Feather or Form.FanCore => 12, Form.Blade => 16, Form.Beam => 30,
        Form.SunRay => 34, Form.Curtain => 42, Form.GrandCross => 31, _ => 24
    };
    private Vector2 Axis0 => Projectile.velocity.SafeNormalize(Vector2.UnitY);
    private float Vanish => 1 - Ease(Live - 1, Live + Fade, Elapsed);
    private float Charge => Ease(0, Warning, Age);
    private bool waiting;

    // Один и тот же отрезок для подсказки, активного луча и столкновения.
    internal void Segment(bool transverse, out Vector2 a, out Vector2 b)
    {
        Vector2 c = Projectile.Center, axis = Axis;
        if (Shard)
        {
            Vector2 tangent = ShardStep(Math.Max(0, Elapsed)).SafeNormalize(axis);
            a = c - tangent * 5;
            b = c + tangent * 5;
        }
        else if (Flying)
        {
            // Древко выходит из портала постепенно, не задевая игрока за ним.
            float length = Kind == Form.Lance ? 98 : 65;
            a = c - axis * Math.Min(length, Math.Max(0, Elapsed + 1) * Speed);
            b = c + axis * 3;
        }
        else if (Kind == Form.Blade)
        {
            a = c - axis * 36;
            b = c + axis * BladeTip;
        }
        else if (Kind == Form.Beam)
        {
            a = c;
            b = c + axis * BeamRange;
        }
        else if (IsCross)
        {
            float length = Kind == Form.GrandCross ? 708f : 370f;
            float span = length * .53f;
            Vector2 across = new(-axis.Y, axis.X);
            a = transverse ? c - across * span : c - axis * length;
            b = transverse ? c + across * span : c + axis * length;
        }
        else
        {
            a = c - axis * 1350;
            b = c + axis * 1350;
        }
    }

    public override void AI()
    {
        Aster parent = Parent;
        if (parent == null || parent.Act is Move.Exit or Move.Ascend ||
            Shard != (parent.Act == Move.Requiem) ||
            (Kind == Form.Blade && !parent.Dashing) ||
            (Kind == Form.Beam && (parent.Act != Move.Gaze || parent.Eye == null)))
        {
            // При входе в мир снаряд может прийти до синхронизации его владельца.
            if (Main.netMode == NetmodeID.MultiplayerClient && Age == 0 && Projectile.localAI[0]++ < 10)
            {
                waiting = true;
                return;
            }
            Projectile.Kill();
            return;
        }

        waiting = false;
        Projectile.ai[1]++;
        if (Kind == Form.Blade) Projectile.Center = parent.Hand(Sign);
        if (Kind == Form.Beam) Projectile.Center = parent.Eye.Center;
        if (Shard && Active) Projectile.Center += ShardStep(Elapsed);
        if (Flying && Active) Projectile.Center += Axis * Speed;
        if (Elapsed >= Live + (Flying || Kind == Form.Blade ? 0 : Fade))
        {
            Projectile.Kill();
            return;
        }
        if (Main.dedServ || Shard) return;
        if (Elapsed == 0 && Kind is not (Form.Blade or Form.Feather))
        {
            var sound = (Flying ? SoundID.Item1 : SoundID.Item33) with
            {
                Pitch = Flying ? -.14f : -.38f, Volume = Flying ? .37f : .52f,
                MaxInstances = 1, SoundLimitBehavior = SoundLimitBehavior.IgnoreNew
            };
            SoundEngine.PlaySound(sound, Projectile.Center);
        }
    }

    public override bool? CanDamage() => !waiting && Active ? null : false;

    private bool Touch(Rectangle target, bool transverse)
    {
        Segment(transverse, out Vector2 a, out Vector2 b);
        float at = 0;
        return Collision.CheckAABBvLineCollision(target.TopLeft(), target.Size(), a, b, Width, ref at);
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        => Active && (Touch(targetHitbox, false) || (IsCross && Touch(targetHitbox, true)));
}

using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ModLoader;
using static gegwdwdw.Content.Items.Weapons.ArmsBalance;
using static gegwdwdw.Content.Items.Weapons.WraithArt;
using static gegwdwdw.Content.Items.Weapons.HeldSpirit;

namespace gegwdwdw.Content.Items.Weapons;

// ЛКМ Призрачной Раны. В SleeveCast.Grip уже выбрана точка в пределах GripReach.
// ai[0] задаёт наклон ладоней, ai[1] и ai[2] — положение игрока при вызове.
public sealed class WraithRake : ModProjectile
{
    // На 4-м тике когти идут навстречу друг другу. На 6-м они сдавливают цель.
    // После 11-го тика ладони расходятся без урона.
    private const int SweepStart = 4, Contact = 6, Release = 11;
    private const float OpenGap = 32f / 3f * GraspScale;
    private const float ClosedGap = 3f * GraspScale;
    private static readonly Vector2 Palm = new(9f, SleeveHeight * .5f);

    // Области в пикселях исходного кадра Sleeve.png до поворота и масштабирования.
    // В обоих кадрах совпадают манжета и запястье. Отдельно описаны пальцы и кулак.
    // Прямоугольники можно сверить с PNG даже на сервере, где графика не загружается.
    private static readonly Rectangle[] WristParts = {
        new(0, 3, 6, 4), new(1, 2, 2, 6)
    };
    private static readonly Rectangle[] Fingers = {
        new(5, 2, 7, 1), new(6, 3, 4, 1), new(6, 4, 2, 2),
        new(7, 1, 5, 1), new(8, 0, 2, 1), new(10, 5, 1, 1),
        new(6, 6, 6, 2), new(7, 8, 3, 1)
    };
    private static readonly Rectangle[] Fist = {
        new(6, 3, 6, 4), new(6, 2, 5, 6), new(7, 1, 3, 1)
    };

    private Vector2 CastOrigin => new(Projectile.ai[1], Projectile.ai[2]);
    private int Tick => (int)Projectile.localAI[0];
    private bool Striking => Tick >= SweepStart && Tick <= Release;
    // И рисунок, и проверка попадания читают один и тот же кадр.
    private int Pose => Tick < SweepStart ? 1 : Tick <= Contact || Tick > Release ? 2 : 3;
    private Vector2 axis, normal;
    private float gap, angle;
    public override string Texture => Root + "Sleeve";
    public override bool ShouldUpdatePosition() => false;

    public override void SetDefaults()
    {
        // Общая рамка вмещает наклонённые ладони целиком, в том числе внешние манжеты.
        float corner = new Vector2(Palm.X, Palm.Y).Length() * GraspScale;
        Projectile.width = Projectile.height = 2 * (int)MathF.Ceiling(OpenGap + corner);
        Projectile.aiStyle = -1;
        Projectile.DamageType = Spirit.Instance;
        Projectile.friendly = true;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = GripLife;
        Projectile.penetrate = -1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1; // Один удар по цели за весь захват обеими ладонями.
    }

    public override void AI()
    {
        Projectile.localAI[0] = GripLife - Projectile.timeLeft + 1;
        float close = Ease(1f, Contact + 1f, Tick);
        float release = Ease(Release, GripLife, Tick);
        // gap — расстояние от точки прицела до центра каждой ладони.
        gap = MathHelper.Lerp(OpenGap, ClosedGap, close) + 4f * GraspScale * release;
        angle = Projectile.ai[0] * (.39f - .26f * close + .12f * release);
        axis = angle.ToRotationVector2();
        normal = Normal(axis);
        if (Main.dedServ) return;
        Lighting.AddLight(Projectile.Center, new Vector3(.07f, .22f, .13f) * close * (1f - release));
        // В начале каждой записи есть 4 тика шороха (около 67 мс).
        // Запускаем её заранее, чтобы удар совпадал со смыканием ладоней.
        // На всю хватку звучит один взмах, сколько бы целей она ни задела.
        if (Tick == Contact - 4)
            SoundEngine.PlaySound(SleeveSounds.NextGrip(), Projectile.Center);
        if (Tick == Contact) Sparks(Projectile.Center, 5, 1.8f);
    }

    public override bool? CanDamage() => Striking ? null : false;

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!Striking || !projHitbox.Intersects(targetHitbox)) return false;
        Vector2 half = new(targetHitbox.Width * .5f, targetHitbox.Height * .5f);
        Vector2 target = targetHitbox.TopLeft() + half;
        Vector2 center = Projectile.Center;

        // До смыкания воздух между пальцами безопасен. При сжатии захватываем
        // и саму точку прицела, даже если туда попал очень маленький противник.
        if (Tick >= Contact && Touches(targetHitbox, target, half, center, gap, 2f * GraspScale))
            return true;

        // Вторая ладонь зеркальна по оси захвата. Её высота и наклон остаются теми же.
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 pivot = center + axis * (side * gap);
            if (HitsParts(WristParts, side, pivot, targetHitbox, target, half)
                || HitsParts(Pose == 2 ? Fingers : Fist, side, pivot, targetHitbox, target, half))
                return true;
        }
        return false;
    }

    // Переносим центр каждого участка из координат кадра в мир ровно как в PreDraw.
    private bool HitsParts(Rectangle[] parts, int side, Vector2 pivot, Rectangle box, Vector2 target, Vector2 half)
    {
        foreach (Rectangle part in parts)
        {
            float x = part.X + part.Width * .5f - Palm.X;
            float y = part.Y + part.Height * .5f - Palm.Y;
            Vector2 point = pivot + (normal * y - axis * (side * x)) * GraspScale;
            if (Touches(box, target, half, point, part.Width * .5f * GraspScale, part.Height * .5f * GraspScale))
                return true;
        }
        return false;
    }

    // Пересечение двух прямоугольников проверяется по четырём осям. Две оси
    // принадлежат врагу, две — повёрнутой ладони. Пустые углы рамки не бьют.
    private bool Touches(Rectangle box, Vector2 target, Vector2 half, Vector2 point, float w, float h)
    {
        Vector2 delta = target - point;
        float c = MathF.Abs(axis.X), s = MathF.Abs(axis.Y);
        if (MathF.Abs(delta.X) > half.X + w * c + h * s
            || MathF.Abs(delta.Y) > half.Y + w * s + h * c
            || MathF.Abs(Vector2.Dot(delta, axis)) > w + half.X * c + half.Y * s
            || MathF.Abs(Vector2.Dot(delta, normal)) > h + half.X * s + half.Y * c) return false;

        // Ограничение в 12 блоков уже применено к центру. Второе ограничение
        // по дальности отрезало видимую часть ладони на краю атаки. Стены сохраняем.
        Vector2 contact = box.ClosestPointInRect(point);
        return SpiritContact.Visible(Projectile.Center, contact) && SpiritContact.Visible(CastOrigin, contact);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        float fade = Ease(0f, 3f, Tick) * (1f - Ease(Release, GripLife, Tick));
        Vector2 center = Projectile.Center;
        // Поворот второй ладони на 180° вместе с отражением направляет пальцы внутрь.
        for (int side = -1; side <= 1; side += 2)
        {
            float rotation = angle + (side < 0 ? 0f : MathHelper.Pi);
            Sprite(Sleeve, SleeveFrames, Pose, center + axis * (side * gap), Palm, rotation,
                GraspScale, Color.White * (.90f * fade), side > 0);
        }
        // Дух — только эффект, отдельного попадания от него нет.
        if (Tick >= Contact)
        {
            float rise = Ease(Contact, GripLife, Tick);
            Vector2 head = center - Vector2.UnitY * (8f * GraspScale * rise);
            Soul(head, -MathHelper.PiOver2, (.10f + .06f * rise) * GraspScale, Tick, .78f * (1f - rise));
        }
        return false;
    }
}

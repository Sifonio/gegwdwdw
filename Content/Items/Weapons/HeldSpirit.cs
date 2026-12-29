using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Items.Weapons;

// Общая основа только для двух удерживаемых атак. velocity хранит прицел, а не скорость.
// ai[0] — приём, ai[1] — длительность обычного взмаха, ai[2] — возраст текущей фазы.
public abstract class HeldSpirit : ModProjectile
{
    protected int Move => (int)Projectile.ai[0];
    protected int Duration => Math.Clamp((int)Projectile.ai[1], 10, 120);
    protected int Age => (int)Projectile.ai[2];
    protected int Side => Projectile.velocity.X < 0f ? -1 : 1;
    protected Vector2 Aim => Projectile.velocity.SafeNormalize(Vector2.UnitX * Side);
    protected Vector2 Origin => Projectile.Center;
    protected bool IsOwner => Projectile.owner == Main.myPlayer;
    protected abstract int Weapon { get; }

    public override bool ShouldUpdatePosition() => false;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 16;
        Projectile.aiStyle = -1;
        Projectile.DamageType = Spirit.Instance;
        Projectile.friendly = true;
        Projectile.hide = true; // Рисуется через player.heldProj в слое оружия.
        Projectile.ignoreWater = true;
        Projectile.tileCollide = false;
        Projectile.penetrate = -1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.timeLeft = 180; // Предохранитель при обрыве связи.
    }

    public sealed override void AI()
    {
        if ((uint)Projectile.owner >= Main.maxPlayers)
        {
            Projectile.Kill();
            return;
        }
        Player p = Main.player[Projectile.owner];
        if (!p.active || p.dead || p.ghost || p.noItems || p.CCed || (IsOwner && p.HeldItem.type != Weapon))
        {
            Projectile.Kill();
            return;
        }
        Projectile.Center = p.MountedCenter;
        Projectile.ai[2]++;
        p.ChangeDir(Side);
        UpdatePose(p);
        if (!Projectile.active) return;
        Projectile.direction = Projectile.spriteDirection = Side;
        p.heldProj = Projectile.whoAmI;
    }

    protected abstract void UpdatePose(Player p);

    // Угол задан в мире вдоль предплечья. Нулевой угол составной руки Terraria направлен вниз.
    protected static Vector2 PutHand(Player p, float angle)
    {
        const Player.CompositeArmStretchAmount stretch = Player.CompositeArmStretchAmount.Full;
        float rotation = angle - MathHelper.PiOver2;
        p.SetCompositeArmFront(true, stretch, rotation);
        return p.GetFrontHandPosition(stretch, rotation);
    }

    // Плавный разгон и торможение с нулевой скоростью на границах.
    internal static float Ease(float a, float b, float t)
    {
        float s = Math.Clamp((t - a) / (b - a), 0f, 1f);
        return s * s * (3f - 2f * s);
    }

}

// Единая геометрия для ладоней и луча. Входные расстояния в мировых пикселях.
// Ось единичная. Для каждого врага учитываем весь прямоугольник, включая его края.
internal static class SpiritContact
{
    private static bool Solid(Vector2 point)
        => !WorldGen.InWorld((int)(point.X / 16f), (int)(point.Y / 16f), 1)
            || Collision.IsWorldPointSolid(point, true);

    // Луч проверяет середину и оба края. Для хватки и всплеска достаточно прямой
    // видимости. На склонах приближаемся к границе блока с точностью до 1/4 пикселя.
    internal static float Clear(Vector2 start, Vector2 axis, float length, float halfWidth = 0f)
    {
        Vector2 side = WraithArt.Normal(axis) * halfWidth;
        bool Blocked(Vector2 p) => Solid(p) || (halfWidth > 0f && (Solid(p + side) || Solid(p - side)));
        if (length <= 0f || Blocked(start)) return 0f;
        float free = 0f;
        while (free < length)
        {
            float next = Math.Min(length, free + 2f);
            if (Blocked(start + axis * next))
            {
                for (int i = 0; i < 3; i++)
                {
                    float mid = (free + next) * .5f;
                    if (Blocked(start + axis * mid)) next = mid;
                    else free = mid;
                }
                return free;
            }
            free = next;
        }
        return length;
    }

    internal static bool Visible(Vector2 a, Vector2 b)
    {
        Vector2 delta = b - a;
        float length = delta.Length();
        return length < .01f || Clear(a, delta / length, length) >= length;
    }

    // Пересекаем отрезок с двумя полосами прямоугольника. С параллельной осью
    // работаем отдельно, чтобы вертикальная и горизонтальная атаки не делили на ноль.
    private static bool Clip(float x, float v, float low, float high, ref float enter, ref float exit)
    {
        if (MathF.Abs(v) < .000001f) return x >= low && x <= high;
        float a = (low - x) / v, b = (high - x) / v;
        enter = Math.Max(enter, Math.Min(a, b));
        exit = Math.Min(exit, Math.Max(a, b));
        return enter <= exit;
    }

    // Первое касание отрезка с толщиной. На углах проверяем четверти окружностей,
    // чтобы у целей по диагонали не было лишних попаданий в пустые углы квадрата.
    internal static float Entry(Rectangle box, Vector2 start, Vector2 axis, float length, float radius)
    {
        float first = float.PositiveInfinity;
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? radius : 0f, y = i == 0 ? 0f : radius;
            float enter = 0f, exit = length;
            if (Clip(start.X, axis.X, box.Left - x, box.Right + x, ref enter, ref exit)
                && Clip(start.Y, axis.Y, box.Top - y, box.Bottom + y, ref enter, ref exit))
                first = Math.Min(first, enter);
        }

        for (int i = 0; i < 4; i++)
        {
            Vector2 corner = new Vector2((i & 1) == 0 ? box.Left : box.Right,
                (i & 2) == 0 ? box.Top : box.Bottom) - start;
            float along = Vector2.Dot(corner, axis);
            float across = corner.X * axis.Y - corner.Y * axis.X;
            float gap = radius * radius - across * across;
            if (gap < 0f) continue;
            float reach = MathF.Sqrt(gap);
            if (along + reach >= 0f && along - reach <= length)
                first = Math.Min(first, Math.Max(0f, along - reach));
        }
        return first;
    }
}

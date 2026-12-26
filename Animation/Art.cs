using Microsoft.Xna.Framework;
using static System.MathF;
using static gegwdwdw.Animation.Motion;

namespace gegwdwdw.Animation;

// Полупрозрачные цветные ленты и аддитивные блики работают в одном проходе.
// У цвета с нулевой альфой сохраняется RGB в premultiplied-alpha SpriteBatch.
internal abstract class Canvas
{
    internal abstract void Stroke(Vector2 a, Vector2 b, float width, Color color);
    internal abstract void Blade(Vector2 pos, float angle, float scale, Color tint, bool ghost);
}

internal static partial class Art
{
    private static readonly Color Ice = new(62, 222, 255, 36);
    private static readonly Color Blue = new(28, 92, 195, 68);
    private static readonly Color White = new(224, 255, 255, 82);
    private static readonly Color Bone = new(255, 230, 177, 76);
    private static readonly Color Ember = new(255, 106, 38, 38);
    private static readonly Color Gold = new(255, 193, 96, 54);
    private static readonly Color Deep = new(15, 35, 82, 157);

    internal static void Draw(Canvas c, WeaponKind kind, int stage, float time)
    {
        float t = Sat(time);
        Pose pose = At(kind, stage, t);
        bool fin = stage == 2;
        float charge = Sin(PI * Sat(t / .23f));
        Color tone = kind switch
        {
            WeaponKind.Dagger => Gold,
            WeaponKind.Scythe => Steel,
            _ => Ice
        };
        if (charge > .03f)
        {
            for (int i = 0; i < (fin ? 7 : 3); i++)
            {
                Vector2 v = Unit(i * 2.4f + t * 5f);
                Vector2 p = pose.Grip + v * (26f - 92f * t);
                c.Stroke(p, p + v * (3f + charge * 4f), 1.15f, tone * (.62f * charge));
            }
        }

        if (kind == WeaponKind.Sword) Soul(c, stage, t);
        else if (kind == WeaponKind.Claws) Rake(c, stage, t);
        else if (kind == WeaponKind.Scythe) Reap(c, stage, t);
        else Thrust(c, stage, t);

        // Призрачные копии повторяют предыдущие положения. Настоящее оружие всегда сверху.
        for (int i = fin ? 5 : 3; i >= 1; i--)
        {
            float u = t - i * (fin ? .022f : .032f);
            if (u <= .03f || u > .81f || Pass(kind, stage, u) != Pass(kind, stage, t)) continue;
            Pose old = At(kind, stage, u);
            float energy = Sat((old.Tip - pose.Tip).Length() / 15f);
            c.Blade(old.Grip, old.Angle, old.Scale, tone * (energy * .43f / (i + .4f)), true);
        }
        c.Blade(pose.Grip, pose.Angle, pose.Scale, Color.White, false);

        float speed = Sat((pose.Tip - At(kind, stage, t - .032f).Tip).Length() / 14f);
        if (speed > .07f) Star(c, pose.Tip, 2.2f + speed * 4.5f, pose.Angle + .8f, tone, speed * .77f);
        if (charge > .05f) Star(c, pose.Grip + Unit(pose.Angle) * 7f, 4f + charge * 4f, t * 4f, Ice, charge);
    }

    private static void Star(Canvas c, Vector2 p, float size, float angle, Color tone, float energy)
    {
        Vector2 a = Unit(angle) * size, b = new Vector2(-a.Y, a.X) * .63f;
        c.Stroke(p - a, p + a, 1.5f, tone * energy);
        c.Stroke(p - b, p + b, 1.25f, tone * energy);
        c.Stroke(p - a * .24f, p + a * .24f, 2.8f, White * energy);
    }

    private static void Sparks(Canvas c, Vector2 p, float age, float angle, Color tone, int count, float spread, float length)
    {
        if (age <= 0f || age >= 1f) return;
        for (int i = 0; i < count; ++i)
        {
            float v = ((i * 43 + 17) % 97) / 97f;
            float w = ((i * 61 + 29) % 89) / 89f;
            Vector2 dir = Unit(angle + (v - .5f) * spread);
            Vector2 cur = p + dir * (length * (.37f + .63f * w) * (1f - (1f - age) * (1f - age)));
            cur.Y += age * age * 10f;
            float shine = (1f - age) * (.5f + w * .5f);
            c.Stroke(cur - dir * (1f + shine * 8f), cur, i % 3 == 0 ? 2f : 1f, (i % 4 == 0 ? White : tone) * shine);
            if (i % 5 == 0) Star(c, cur, 3f, age * 2f, tone, shine);
        }
    }

    // Дуга с переменной толщиной. Узкий светлый край, полупрозрачное цветное тело.
    private static void Ribbon(Canvas c, Vector2 center, float start, float sweep,
        float radius, float width, Color tone, float energy, int segments)
    {
        if (energy < .025f || Abs(sweep) < .02f) return;
        Vector2 previous = center + Unit(start) * radius;
        for (int i = 1; i <= segments; ++i)
        {
            float f = i / (float)segments;
            float k = Sin(PI * (i - .5f) / segments);
            Vector2 b = center + Unit(start + sweep * f) * radius;
            float strength = energy * Sqrt(k);
            c.Stroke(previous, b, width * k + 1f, tone * (strength * .32f));
            c.Stroke(previous, b, .85f + width * .19f * k, Color.Lerp(tone, White, .6f) * strength);
            previous = b;
        }
    }
}

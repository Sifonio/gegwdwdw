using Microsoft.Xna.Framework;
using static System.MathF;
using static gegwdwdw.Animation.Motion;

namespace gegwdwdw.Animation;

internal static partial class Art
{
    // Холодный стальной цвет для железного лезвия
    private static readonly Color Steel = new(195, 212, 226, 72);

    private static void Reap(Canvas c, int stage, float t)
    {
        bool fin = stage == 2;
        float sign = stage == 1 ? -1f : 1f;
        float q = Ease(.19f, fin ? .85f : .69f, t);
        float energy = Ease(.17f, .30f, t) * (1f - Ease(fin ? .77f : .63f, 1f, t));

        // Должно совпадать с углами в Motion.cs
        float angle = -2.15f + (fin ? 8.35f : 3.95f) * q;
        float sweep = Min(fin ? 5.1f : 3.6f, angle + 2.15f);
        float radius = fin ? 72f : 65f;

        if (energy > .025f)
        {
            float start = sign * (angle - sweep);

            // Темная тень за взмахом, стальное тело и острая белая кромка лезвия
            Ribbon(c, Vector2.Zero, start, sweep * sign, radius - 10f, 22f, Deep, energy * .85f, 24);
            Ribbon(c, Vector2.Zero, start, sweep * sign, radius, 12f, Steel, energy, 28);
            Ribbon(c, Vector2.Zero, start - .08f * sign, sweep * sign * .92f, radius + 4f, 2.5f, White, energy * .75f, 24);

            // Металлический блик на острие косы
            Vector2 tip = Unit(sign * angle) * (radius + 2f);
            Star(c, tip, fin ? 9f : 6f, sign * angle + .6f, Steel, energy);
        }

        if (fin)
            Sparks(c, new Vector2(60, 0), (t - .38f) / .58f, 0f, Steel, 16, PI * 2f, 36f);
        else
            Sparks(c, new Vector2(54, 0), (t - .42f) / .54f, sign * .85f, Bone, 8, 2.4f, 28f);
    }
}
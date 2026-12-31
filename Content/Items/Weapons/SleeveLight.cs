using Microsoft.Xna.Framework;
using static System.MathF;
using Terraria;
using static gegwdwdw.Content.Items.Weapons.ArmsBalance;
using static gegwdwdw.Content.Items.Weapons.WraithArt;

namespace gegwdwdw.Content.Items.Weapons;

// Малахитовый поток Призрачной Раны. Лица и обрывки дыма — только части анимации.
// Урон всего потока и область в конце рассчитываются единожды в SleeveCast.
internal static class SleeveLight
{
    // Дух пытается высвободиться из пальцев. В конце заряда рука притягивает его обратно.
    internal static void Gather(Vector2 focus, float angle, float power, int age)
    {
        Vector2 forward = angle.ToRotationVector2();
        float rise = Sin(power * MathHelper.Pi);
        Vector2 head = focus + forward * (5f + 12f * rise)
            - Vector2.UnitY * (9f * rise + 2.2f * Sin(age * .19f));
        float opacity = HeldSpirit.Ease(0f, .32f, power);
        // Полупрозрачные отголоски тянутся от запястья к лицу духа.
        for (int i = 2; i >= 0; --i)
        {
            Vector2 offset = Vector2.UnitY * (i * 3f * Sin(age * .16f + i));
            Soul(head - forward * (i * 6f) + offset, angle, .28f + power * .38f,
                age + i * 2, opacity * (i == 0 ? .9f : .19f));
        }
    }

    // Несколько разорванных струй с разными фазами формируют неровные края потока.
    private static Vector2 Smoke(Vector2 from, Vector2 to, Vector2 normal, float f, float age, int layer)
    {
        float phase = layer * 1.77f;
        float drift = Sin(f * 14f - age * .43f + phase) * 3.2f
            + Sin(f * 31f - age * .68f - phase) * 1.5f;
        float offset = (layer * 4.4f + drift) * Sin(PI * f);
        return Vector2.Lerp(from, to, f) + normal * offset;
    }

    internal static void Beam(Vector2 start, Vector2 end, Vector2 axis, int age)
    {
        float fade = 1f - HeldSpirit.Ease(BeamTicks - 5f, BeamTicks + 1f, age);
        float rush = HeldSpirit.Ease(0f, 3f, age);
        float length = Vector2.Distance(start, end);
        Vector2 normal = Normal(axis);
        int steps = System.Math.Max(1, (int)Ceiling(length / 6f));
        float angle = axis.ToRotation();
        // Центр плотный, боковые языки расходятся и растворяются.
        for (int layer = -2; layer <= 2; ++layer)
        {
            Vector2 prev = start;
            for (int i = 1; i <= steps; i++)
            {
                float f = i / (float)steps;
                Vector2 next = Smoke(start, end, normal, f, age, layer);
                float ripple = .5f + .5f * Cos(f * 24f - age * .89f + layer * 2f);
                if (layer == 0)
                {
                    Line(prev, next, BeamWidth * fade, Mist * (.80f * fade));
                    Line(prev, next, (3f + 2f * ripple) * fade, Malachite * (.82f * fade));
                }
                else if (ripple > .21f)
                {
                    float density = (Abs(layer) == 1 ? .47f : .28f) * fade;
                    Line(prev, next, 1.3f + ripple * 4f, Mist * density);
                    Line(prev, next, 1f + ripple * 1.8f, Pearl * (density * ripple));
                }
                prev = next;
            }
        }

        // Из ладони одна за другой вырываются души. На коротком луче число лиц уменьшается.
        int count = System.Math.Clamp((int)(length / 67f), 0, 4);
        for (int i = 0; i < count; ++i)
        {
            float f = (age * .079f + i / (float)count) % 1f;
            Vector2 head = Smoke(start, end, normal, f, age, i % 2 == 0 ? -1 : 1);
            Soul(head, angle, .63f + .16f * Sin(f * PI), age + i * 4, fade * Sqrt(Sin(PI * f)) * .96f);
        }
        // Место попадания отмечает сам дух. Радиус урона остаётся в расчёте столкновений.
        Soul(end, angle, .5f + rush * .34f, age, .94f * fade);

        // При попадании три силуэта вырываются вверх и в стороны в пределах всплеска.
        for (int i = -1; i <= 1; i++)
        {
            float f = HeldSpirit.Ease(1f, BeamTicks, age + i * 1.6f);
            float a = -MathHelper.PiOver2 + i * 1.09f;
            Vector2 head = end + a.ToRotationVector2() * (BurstRadius * f * .93f);
            Soul(head, a, .31f + .15f * f, age + i + 1, .84f * Sin(f * PI));
        }
    }
}

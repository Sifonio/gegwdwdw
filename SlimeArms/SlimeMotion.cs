using System;
using Microsoft.Xna.Framework;
using static System.MathF;
using static gegwdwdw.SlimeArms.SlimeTuning;

namespace gegwdwdw.SlimeArms;

// Общие формулы отрисовки и урона. Взмах описан долей времени t от 0 до 1.
internal static class SlimeMotion
{
    // Плавное ускорение и замедление на участке [a,b].
    internal static float Ease(float a, float b, float t)
    {
        float s = Math.Clamp((t - a) / (b - a), 0f, 1f);
        return s * s * (3f - 2f * s);
    }

    // u идёт от 0 до 1 и обратно только в переднем полупространстве.
    // В начале и конце небольшой замах, в середине быстрый боковой срез.
    internal static float SweepX(int move, float t)
    {
        float u = .09f - .09f * Ease(0f, .14f, t)
            + Ease(.14f, .72f, t) - .09f * Ease(.72f, 1f, t);
        return move == 0 ? u : 1f - u;
    }

    // Сторона взгляда зеркалит весь овал, а не только направление вращения.
    // Даже ближняя точка и рукоять остаются перед грудью персонажа.
    internal static Vector2 KnifeGrip(Vector2 center, float u, int side)
        => center + new Vector2(side * (12f + 6f * u), 3f - 2f * u);

    internal static Vector2 KnifeTip(Vector2 center, float u, int side, int move)
    {
        float x = NearTip + (FarTip - NearTip) * u;
        float z = 4f * u * (1f - u);
        float y = -5f + 5f * u + (move == 0 ? -1f : 1f) * KnifeBow * z;
        return center + new Vector2(side * x, y);
    }

    // Первые два разреза рисуют встречные дуги. На третьем рука дважды
    // меняет направление, а затем резко возвращает клинок в центр часов.
    internal static float RapierAngle(int move, float t, int side)
    {
        if (move == 7)
        {
            float snap = .74f - 1.65f * Ease(.04f, .32f, t)
                + 1.77f * Ease(.32f, .60f, t) - .99f * Ease(.60f, .79f, t)
                + .10f * Ease(.79f, 1f, t);
            return side * HalfArc * snap;
        }
        float cut = -.66f - .34f * Ease(0f, .18f, t)
            + 1.98f * Ease(.18f, .57f, t) - .48f * Ease(.59f, .89f, t);
        return side * (move == 5 ? 1f : -1f) * HalfArc * cut;
    }

    // Яркость следа и вынос руки на основном участке взмаха.
    internal static float Power(float t)
        => Ease(.13f, .4f, t) - Ease(.61f, .94f, t);

    // Разные интервалы контакта для горизонтального прохода и дуги.
    internal static bool Live(int move, float t)
        => move < 2 ? t >= .14f && t <= .74f
            : move == 7 ? t >= .09f && t <= .80f : t >= .16f && t <= .68f;

    // Рост только при первом нажатии. Дальше размер постоянен, меняется лишь угол.
    internal static float Inflation(float age)
        => Ease(0f, InflateTicks, age);

    internal static float Bob(float age, int side)
        => -side * ClotAngle * Sin(2f * PI * age / BobTicks);

    // Распределяем выход разломов по второй половине взмаха.
    internal static float ShotTime(int index)
        => .45f + .43f * index / Math.Max(1, RiftCount - 1);
}

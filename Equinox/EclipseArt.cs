using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Localization;
using static System.MathF;
using static gegwdwdw.Equinox.Pattern;

namespace gegwdwdw.Equinox;

internal static partial class SkyArt
{
    // Два тонких небесных шлейфа за силуэтом. Яркая короткая грань всегда
    // направлена по движению. По длине следа цвет плавно сходит на нет.
    private static void Comets(SpriteBatch b, Vector2 c, float time, float radius, float tilt,
        Color warm, Color cold, float alpha)
    {
        if (alpha < .01f) return;
        Vector2 At(float a) => c + (Dir(a) * new Vector2(radius, radius * .55f)).RotatedBy(tilt);
        for (int d = 0; d < 2; d++)
        {
            Color tone = d == 0 ? warm : cold;
            float a = time + PI * d;
            Vector2 start = At(a);
            for (int i = 1; i <= 20; i++)
            {
                float k = 1 - i * .048f;
                Vector2 end = At(a - i * .074f);
                Line(b, start, end, 5f * k, Shadow * (.47f * alpha * k));
                Line(b, start, end, 2.8f * k, Color.Lerp(tone, White, k * k * .5f) * (alpha * k));
                start = end;
            }
            Star(b, At(a), 6, tone, alpha);
        }
    }

    // Обшитые золотом ленты за плечами отклоняются при движении.
    private static void Streamer(SpriteBatch b, Aster boss, Vector2 c, float time, int d, float dark, float alpha)
    {
        Color cloth = Color.Lerp(d < 0 ? new Color(51, 35, 100) : new Color(154, 60, 33),
            new Color(35, 64, 124), dark);
        Color trim = Color.Lerp(d < 0 ? Lilac : Gold, Ice, dark);
        Vector2 root = c + new Vector2(d * 56, -42);
        Vector2 v = boss.NPC.velocity;
        Vector2 previous = root;
        for (int i = 1; i <= 18; i++)
        {
            float u = i / 18f;
            float wave = Sin(8 * u - time * 3.7f + d);
            float x = 81 * u + 33 * Sin(PI * u) + 22 * u * wave;
            float y = (179 - 27 * boss.Cast) * u + u * 13 * Cos(7 * u - time * 3.7f);
            Vector2 next = root + new Vector2(d * x, y) - v * (u * u * 4.25f);
            Vector2 axis = (next - previous).SafeNormalize(Vector2.UnitY);
            float w = 12 * (1 - u * .77f) + 2 * wave;
            Vector2 edge = new Vector2(-axis.Y, axis.X) * (d * w * .38f);
            Line(b, previous - axis, next + axis, w + 3, Shadow * (.89f * alpha));
            Line(b, previous - axis, next + axis, w, cloth * alpha);
            Line(b, previous + edge, next + edge, 1.7f, trim * alpha);
            previous = next;
        }
    }

    private static void Fissures(SpriteBatch b, Vector2 c, int t)
    {
        for (int j = 0; j < 5; j++)
        {
            int birth = 148 + j * 40;
            float k = Ease(birth, birth + 28, t);
            float alpha = k * (1 - Ease(485 + 13 * j, 561 + 12 * j, t));
            if (alpha < .01f) continue;
            float a = j * Tau / 5 - .33f;
            Vector2 start = c + Dir(a) * 17;
            for (int i = 1; i <= 6; i++)
            {
                float s = i / 6f;
                Vector2 offset = Dir(a + Sin(j * 7 + i * 4) * .17f) * (s * k);
                Vector2 end = c + Dir(a) * 17 + offset * new Vector2(44, 64);
                Line(b, start, end, 4, Shadow * alpha);
                Line(b, start, end, 1.7f, (j % 2 == 0 ? Gold : Ice) * alpha);
                start = end;
            }
            if (t <= birth + 42) Star(b, start, 8, Pearl, alpha);
        }
    }

    private static void DrawRequiem(SpriteBatch b, Vector2 c, int t)
    {
        float dim = 1 - Ease(Shatter, RequiemTicks, t);
        Vector2 chest = c - Vector2.UnitY * 10;
        float turn = t * .009f;
        float ring = 174 + Ease(0, 100, t) * 24 - Ease(645, Shatter, t) * 150;
        Comets(b, chest, t * .031f, ring * 1.17f, -.34f, Gold, Ice, dim * .95f);
        Comets(b, chest, -t * .024f, ring * 1.11f, .52f, Ice, Lilac, dim * .78f);
        // Пятнадцать дуг на циферблате гаснут по одной в секунду.
        for (int i = 0; i < 15; i++)
        {
            float a = i * Tau / 15 - PI / 2;
            float left = MathHelper.Clamp(i + 1 - t / 60f, 0, 1);
            Color tint = (i % 2 == 0 ? Ice : Gold) * (.79f * dim);
            if (left > 0)
            {
                Arc(b, chest, ring, a, .364f, 5, 4, Shadow * (.62f * dim));
                Arc(b, chest, ring, a, .364f * left, 5, 2, tint);
                Vector2 ray = Dir(a);
                Line(b, chest + ray * (ring - 5), chest + ray * (ring + 7), 2, tint);
            }
            float u = (t - i * 60) / 60f;
            if (u >= 0 && u < 1)
            {
                Vector2 v = Dir(a + left * .364f);
                Star(b, chest + v * ring, 13, Pearl, dim);
            }
        }
        // Искры уносятся вверх, а камень падает вниз.
        for (int j = 0; j < 32; j++)
        {
            float u = (t * .009f + j * .38197f) % 1;
            float radius = (41 + 103 * u) * (1 - .5f * Ease(600, 830, t));
            Vector2 v = chest + new Vector2(Cos(j * 2.4f + turn * 3 + u) * radius, 105 - 289 * u);
            Line(b, v, v + new Vector2(1, 5 + j % 4), 1.6f,
                (j % 2 == 0 ? Gold : Ice) * (dim * Sin(PI * u) * .76f));
        }

        if (t < 35) Burst(b, chest, Ease(0, 35, t), Pearl, 236);
        if (t >= FallStart && t < FallStart + 32) Burst(b, chest, Ease(FallStart, FallStart + 32, t), Gold, 213);
        if (t >= EclipseStart && t < EclipseStart + 36) Burst(b, chest, Ease(EclipseStart, EclipseStart + 36, t), Ice, 204);
        Statue(b, c, t);
        Fissures(b, chest, t);
        if (t < Shatter)
        {
            float k = Ease(515, 734, t);
            float collapse = 1 - Ease(804, Shatter, t);
            float scale = (2 + 1.42f * k + .09f * Sin(t * .14f)) * collapse;
            Glow(b, chest, 103 + k * 69, Ice, .66f);
            Arc(b, chest, 20 * scale, turn, PI * 1.29f, 24, 2, Gold * (.8f * k));
            Arc(b, chest, 22 * scale, -turn, PI * 1.56f, 24, 2, Ice * (.89f * k));
            Sprite(b, "Moon", chest, White, scale, turn * .35f);
        }
        else
        {
            float f = Ease(Shatter, RequiemTicks, t);
            Burst(b, chest, f, Ice, 314);
            for (int j = 0; j < 20; j++)
            {
                float a = j * 2.4f + .39f * f;
                Vector2 v = Dir(a);
                Vector2 z = chest + v * (f * (165 + j % 5 * 36));
                Line(b, z, z + v * (34 * dim), 2.5f * dim, (j % 2 == 0 ? Ice : Gold) * dim);
            }
            Star(b, chest, 47 * dim, Pearl, dim);
        }
    }

    private static void FinaleTimer(SpriteBatch b, int t)
    {
        Vector2 c = new(Main.screenWidth * .5f, 48);
        int left = (RequiemTicks - t + 59) / 60;
        string title = Language.GetTextValue("Mods.gegwdwdw.Equinox.Finale") + "   " + left;
        Line(b, c - new Vector2(128, 0), c + new Vector2(128, 0), 40, Shadow * .86f);
        Utils.DrawBorderString(b, title, c + new Vector2(0, -14), Pearl, .84f, .5f, 0);
        for (int j = 0; j < 15; j++)
        {
            Vector2 v = c + new Vector2((j - 7) * 15, 11);
            float rem = MathHelper.Clamp((j + 1) - t / 60f, 0, 1);
            Line(b, v - Vector2.UnitX * 6, v + Vector2.UnitX * 6, 4, Shadow);
            Line(b, v - Vector2.UnitX * 6, v + Vector2.UnitX * (12 * rem - 6), 4, j % 2 == 0 ? Ice : Gold);
        }
    }
}

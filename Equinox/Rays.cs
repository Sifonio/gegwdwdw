using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static gegwdwdw.Equinox.SkyArt;
using static gegwdwdw.Equinox.Pattern;

namespace gegwdwdw.Equinox;

public sealed partial class AstralStrike
{
    // Цветная кромка совпадает с Segment. Во время затухания остаётся только
    // рассеянный свет, чтобы игрок мог отличить его от опасной белой сердцевины.
    private void PaintLine(SpriteBatch b, Vector2 screen, bool across, Color tone)
    {
        Segment(across, out Vector2 a, out Vector2 z);
        a -= screen;
        z -= screen;
        Vector2 normal = (z - a).SafeNormalize(Vector2.UnitY).RotatedBy(MathHelper.PiOver2);
        if (Elapsed < 0)
        {
            float k = Charge;
            Line(b, a, z, Width, tone * (.045f + k * .11f));
            Line(b, a, z, 4, Shadow * (.38f + .39f * k));
            Line(b, a, z, 1.8f, Color.Lerp(tone, Pearl, k * .45f) * (.56f + .41f * k));
            for (int d = -1; d <= 1; d += 2)
            {
                Vector2 shift = normal * (d * (Width * .5f + 10 * (1 - k)));
                Line(b, a + shift, z + shift, 1.5f, tone * (.34f + .46f * k));
            }
        }
        else
        {
            float pulse = 1 - Ease(0, 8, Elapsed);
            Line(b, a, z, Width * (1.87f + pulse * .53f), Shine(tone, .13f * Vanish));
            Line(b, a, z, Width * 1.29f, Shine(tone, .25f * Vanish));
            if (Active)
            {
                Line(b, a, z, Width, tone * .84f);
                Line(b, a, z, Width * .62f, Color.Lerp(tone, Color.White, .58f));
                Line(b, a, z, Width * (.26f + .17f * pulse), Color.White);
            }
            else Line(b, a, z, Width * .18f, Shine(tone, Vanish * .53f));
        }

        if (IsCross)
        {
            float alpha = (Elapsed < 0 ? .45f + .55f * Charge : Vanish);
            Star(b, a, Active ? 16 : 8, tone, alpha);
            Star(b, z, Active ? 16 : 8, tone, alpha);
        }
    }

    private void DrawSweep(SpriteBatch b, Vector2 c, Color tone)
    {
        // Пунктир показывает конечное положение. Дуга сокращается за лучом.
        float span = Sweep * Sign;
        float u = Ease(0, Live - 1, Elapsed);
        Vector2 end = Axis0.RotatedBy(span);
        float alpha = (1 - Ease(.79f, 1f, u)) * (.52f + Charge * .32f);
        if (alpha > 0)
        {
            for (int i = 0; i < 32; i++)
            {
                float start = i * BeamRange / 32;
                Line(b, c + end * start, c + end * (start + 32), 2f, tone * alpha);
            }
            float angle = Axis.ToRotation();
            Arc(b, c, 119f, angle, (1 - u) * span, 24, 2, tone * alpha);
            for (int i = 0; i < 4; i++)
            {
                float k = (i + Age * .056f) % 4 * .25f;
                Vector2 v = Axis.RotatedBy((1 - u) * span * k);
                Chevron(b, c + v * 119, new Vector2(-v.Y, v.X) * Sign, 8, Pearl * alpha);
            }
        }
        if (Active)
        {
            Vector2 previous = Axis0.RotatedBy(span * Ease(0, Live - 1, Elapsed - 2));
            Line(b, c, c + previous * BeamRange, Width * .77f, Shine(tone, .19f));
        }
        Glow(b, c, 65 + Charge * 47, tone, Vanish * .29f);
        Star(b, c, 7 + Charge * 10, Pearl, Vanish * .68f);
    }

    private void DrawSpear(SpriteBatch b, Vector2 c, Vector2 axis, Color tone)
    {
        bool lance = Kind == Form.Lance;
        bool core = Kind == Form.FanCore;
        if (Elapsed < 0)
        {
            float k = Charge;
            Vector2 laneEnd = c + axis * (Speed * Live + 3);
            // У венца и веера один источник на весь залп. Ни стопки спрайтов,
            // ни белой вспышки от всех снарядов в одной точке.
            Vector2 start = c + axis * (lance ? 0 : 26);
            Line(b, start, laneEnd, 3.6f, Shadow * (.27f + .23f * k));
            Line(b, start, laneEnd, 1.65f, tone * (.42f + .43f * k));
            for (int i = 0; i < 4; i++)
            {
                Vector2 at = c + axis * (80 + i * 350 + k * 118);
                Chevron(b, at, axis, 5 + k * 3, Color.Lerp(tone, Pearl, k * .66f) * (.57f + .34f * k));
            }
            if (core)
            {
                float radius = 56 - k * 31;
                Glow(b, c, 96, tone, .58f);
                Orbit(b, c, radius, Age * .103f, tone, .92f, 28);
                Arc(b, c, radius + 7, axis.ToRotation(), k * MathHelper.TwoPi, 28, 2, Pearl * .86f);
                Star(b, c, 10 + k * 15, tone);
            }
            if (lance)
            {
                Sprite(b, Sign > 0 ? "Flare" : "Tide", c, Color.White * (.33f + .55f * k),
                    .54f, axis.ToRotation() + MathHelper.PiOver2, 1, new Vector2(19, 4));
                Glow(b, c, 20 + k * 17, tone, .55f);
            }
            return;
        }

        Segment(false, out Vector2 back, out Vector2 front);
        back -= Main.screenPosition;
        front -= Main.screenPosition;
        if (core && Elapsed < 12)
        {
            float k = Ease(0, 12, Elapsed);
            Vector2 launch = c - axis * (Speed * (Elapsed + 1));
            Burst(b, launch, k, tone, 100);
        }
        float shaft = lance ? 98 : 65;
        float grown = Math.Min(1, (Elapsed + 1) * Speed / shaft);
        float wake = MathHelper.Clamp((Elapsed + 1) * Speed - shaft, 0, 76);
        if (wake > 0)
        {
            for (int i = 0; i < 5; i++)
            {
                Vector2 a = back - axis * (wake * i / 5);
                Vector2 z = back - axis * (wake * (i + 1) / 5);
                float fade = 1 - i * .2f;
                Line(b, a, z, Width * fade, Shine(tone, .34f * fade));
                Line(b, a, z, 2.5f * fade, Shine(Pearl, .67f * fade));
            }
        }
        Line(b, back, front, Width, Shine(tone, .23f));
        Sprite(b, Sign > 0 ? "Flare" : "Tide", c, Color.White, (lance ? .54f : .36f) * grown,
            axis.ToRotation() + MathHelper.PiOver2, 1, new Vector2(19, 4));
        Star(b, front, lance ? 11 : 8, tone, grown);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (waiting || Kind == Form.Blade) return false;
        SpriteBatch b = Main.spriteBatch;
        Vector2 screen = Main.screenPosition;
        Vector2 c = Projectile.Center - screen, axis = Axis;
        Color tone = IsCross ? Ice : Sign > 0 ? Gold : Flying ? Ice : Lilac;
        if (Shard)
        {
            DrawCrystal(b, c);
            return false;
        }
        if (Flying)
        {
            DrawSpear(b, c, axis, tone);
            return false;
        }

        PaintLine(b, screen, false, tone);
        if (Kind == Form.Beam) DrawSweep(b, c, tone);
        else if (IsCross)
        {
            PaintLine(b, screen, true, tone);
            float scale = Kind == Form.GrandCross ? 1.36f : .91f;
            float k = Charge;
            Sprite(b, "Crux", c, Color.White * ((.4f + .6f * k) * Vanish),
                scale * (.49f + k * .51f), axis.ToRotation() - MathHelper.PiOver2, 1, new Vector2(35, 75));
            if (Elapsed < 0)
            {
                Orbit(b, c, scale * (79 - 48 * k), Age * .073f, Ice, .93f, 28);
                Arc(b, c, 88 * scale, -MathHelper.PiOver2, k * MathHelper.TwoPi, 36, 2, Pearl * .8f);
            }
            else Burst(b, c, Ease(0, Live + Fade, Elapsed), Ice, 142 * scale);
            Glow(b, c, (Active ? 148 : 59) * scale, Ice, Vanish * .72f);
        }
        else
        {
            float k = Charge;
            float alpha = (.26f + .61f * k) * Vanish;
            for (int j = -2; j <= 2; j++)
            {
                Vector2 at = c + axis * (j * 238 + Sign * ((1 - k) * 112 - Math.Max(0, Elapsed) * 4));
                Star(b, at, 5 + (Active ? 12 : 5) * k, tone, alpha);
            }
        }
        return false;
    }
}

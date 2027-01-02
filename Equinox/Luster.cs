using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;

namespace gegwdwdw.Equinox;

internal static partial class SkyArt
{
    // В исходном Light.png у полупрозрачных пикселей белый RGB.
    // Яркость хранится прямо в RGB, даже при аддитивном смешивании.
    private static Texture2D bloom, jewel;
    private static Texture2D Bloom(SpriteBatch batch)
    {
        if (bloom != null && !bloom.IsDisposed) return bloom;
        const int n = 128;
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float u = (x + .5f) / (n / 2) - 1, v = (y + .5f) / (n / 2) - 1;
            float r = u * u + v * v;
            float rim = Max(0, 1 - r);
            float light = rim * rim * (.66f * Exp(-6 * r) + .34f * Exp(-23 * r));
            px[y * n + x] = Color.White * light;
        }
        bloom = new Texture2D(batch.GraphicsDevice, n, n);
        bloom.SetData(px);
        return bloom;
    }

    internal static void Glow(SpriteBatch b, Vector2 center, float radius, Color c, float intensity)
    {
        if (radius < .5f || intensity < .005f) return;
        float gain = MathHelper.Clamp(intensity, 0, 1) * (radius > 110 ? .49f : .68f);
        Color tint = new Color(c.R, c.G, c.B, (byte)96) * gain;
        b.Draw(Bloom(b), center, null, tint, 0, new Vector2(64, 64), radius / 64f, SpriteEffects.None, 0);
    }

    // Грани сохраняют контраст как на дневном небе, так и в темноте.
    private static Texture2D Jewel(SpriteBatch batch)
    {
        if (jewel != null && !jewel.IsDisposed) return jewel;
        var pixels = new Color[18 * 26];
        for (int y = 0; y < 26; y++)
        for (int x = 0; x < 18; x++)
        {
            float u = x - 8.5f, v = y - 12.5f;
            float r = Abs(u) / 9f + Abs(v) / 13f;
            if (r > 1.04f) continue;
            pixels[y * 18 + x] = r > .82f ? new Color(31, 25, 55) :
                r < .32f || (u < 0 && v < 0) ? White :
                u > 0 && v > 0 ? new Color(107, 104, 173) : new Color(193, 205, 244);
        }
        jewel = new Texture2D(batch.GraphicsDevice, 18, 26);
        jewel.SetData(pixels);
        return jewel;
    }

    internal static void Gem(SpriteBatch batch, Vector2 c, float angle, Color tone, float scale, float alpha)
    {
        if (scale <= .02f || alpha <= .01f) return;
        batch.Draw(Jewel(batch), c, null, tone * alpha, angle, new Vector2(9, 13),
            scale, SpriteEffects.None, 0);
        Vector2 v = Dir(angle - MathHelper.PiOver2) * (4 * scale);
        Line(batch, c - v, c + v, 2 * scale, White * alpha);
    }

    internal static void Clear()
    {
        sprites.Clear();
        Texture2D a = bloom, b = jewel, stone = stoneAtlas;
        bloom = jewel = stoneAtlas = null;
        stoneParts.Clear();
        if (a != null || b != null || stone != null)
            Main.QueueMainThreadAction(() => { a?.Dispose(); b?.Dispose(); stone?.Dispose(); });
    }
}

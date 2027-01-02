using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static gegwdwdw.Equinox.Pattern;

namespace gegwdwdw.Equinox;

internal static partial class SkyArt
{
    // Размеры и силуэты совпадают с частями лунных доспехов. Каждую деталь
    // раскалываем один раз по границам ячеек Вороного, потом двигаем по кускам.
    private readonly struct Chip
    {
        public readonly Vector2 Center;
        public readonly Rectangle Source;
        public readonly int Index;
        public Chip(Vector2 center, Rectangle source, int index)
        {
            Center = center;
            Source = source;
            Index = index;
        }
    }

    private static Texture2D stoneAtlas;
    private static readonly Dictionary<string, List<Chip>> stoneParts = new();
    private const int AtlasWidth = 512;

    private static void PrepareStone(SpriteBatch b)
    {
        if (stoneAtlas != null && !stoneAtlas.IsDisposed) return;
        stoneParts.Clear();
        var pixels = new List<Color>();
        int penX = 1, penY = 1, row = 0, index = 0;
        var random = new Random(95603);
        foreach (string key in new[] { "AstralBody", "LunarMask", "MantleMoon", "FistMoon", "ShoulderMoon", "ArmMoon" })
        {
            Texture2D tex = Get(key);
            int w = tex.Width, h = tex.Height;
            var raw = new Color[w * h];
            var chips = new List<Chip>();
            stoneParts.Add(key, chips);
            // Если сторонний набор ресурсов заменил часть на сжатую текстуру,
            // для неё оставляем цельную деталь и штатное угасание.
            if (tex.Format != SurfaceFormat.Color || w > 256 || h > 256) continue;
            try { tex.GetData(raw); }
            catch (Exception ex) when (ex is NotSupportedException or InvalidOperationException or ArgumentException)
            { continue; }
            int grid = key == "FistMoon" ? 9 : key == "ArmMoon" ? 11 : 14;
            var sites = new List<Vector2>();
            for (int y = 0; y < h; y += grid)
            for (int x = 0; x < w; x += grid)
                sites.Add(new Vector2(x + grid * (.1f + .8f * (float)random.NextDouble()),
                    y + grid * (.1f + .8f * (float)random.NextDouble())));
            int[] owners = new int[w * h];
            var groups = new List<int>[sites.Count];
            for (int k = 0; k < sites.Count; k++) groups[k] = new List<int>();
            for (int i = 0; i < raw.Length; i++)
            {
                owners[i] = -1;
                if (raw[i].A < 8) continue;
                float best = float.MaxValue;
                Vector2 v = new(i % w, i / w);
                for (int k = 0; k < sites.Count; k++)
                {
                    float d = Vector2.DistanceSquared(v, sites[k]);
                    if (d >= best) continue;
                    best = d;
                    owners[i] = k;
                }
                groups[owners[i]].Add(i);
            }
            foreach (var group in groups)
            {
                if (group.Count == 0) continue;
                int left = w, top = h, right = 0, bottom = 0;
                foreach (int i in group)
                {
                    left = Math.Min(left, i % w);
                    top = Math.Min(top, i / w);
                    right = Math.Max(right, i % w);
                    bottom = Math.Max(bottom, i / w);
                }
                int cw = right - left + 1, ch = bottom - top + 1;
                if (penX + cw + 1 >= AtlasWidth)
                {
                    penY += row + 2;
                    penX = 1;
                    row = 0;
                }
                row = Math.Max(row, ch);
                while (pixels.Count < (penY + row + 1) * AtlasWidth) pixels.Add(default);
                Rectangle src = new(penX, penY, cw, ch);
                chips.Add(new Chip(new Vector2(left + cw * .5f, top + ch * .5f), src, index++));
                float plane = (float)random.NextDouble() * .13f;
                foreach (int i in group)
                {
                    int x = i % w, y = i / w;
                    Color c = raw[i];
                    bool high = y == 0 || owners[i - w] != owners[i] || x == 0 || owners[i - 1] != owners[i];
                    bool low = y == h - 1 || owners[i + w] != owners[i] || x == w - 1 || owners[i + 1] != owners[i];
                    float lum = (c.R * .29f + c.G * .58f + c.B * .13f) / 255;
                    float value = .057f + plane + .8f * lum + (high ? .14f : low ? -.24f : 0f);
                    if (random.Next(13) == 0) value -= .09f;
                    Color stone = Color.Lerp(new Color(33, 32, 54), new Color(225, 228, 223),
                        MathHelper.Clamp(value, 0, 1));
                    pixels[(penY + y - top) * AtlasWidth + penX + x - left] = stone * (c.A / 255f);
                }
                penX += cw + 2;
            }
        }
        if (pixels.Count == 0) pixels.AddRange(new Color[AtlasWidth]);
        stoneAtlas = new Texture2D(b.GraphicsDevice, AtlasWidth, pixels.Count / AtlasWidth);
        stoneAtlas.SetData(pixels.ToArray());
    }

    private static void Petrify(SpriteBatch b, string key, int t, Vector2 center, Vector2 pivot,
        Vector2 scale, float angle, int mirror, int start, int span)
    {
        Texture2D tex = Get(key);
        List<Chip> chips = stoneParts[key];
        SpriteEffects flip = mirror < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        if (t <= 242 || chips.Count == 0)
        {
            Vector2 origin = pivot;
            if (mirror < 0) origin.X = tex.Width - origin.X;
            Color tint = chips.Count > 0 ? White : Color.Lerp(White, new Color(153, 159, 178), Ease(20, 200, t));
            b.Draw(tex, center, null, tint * (1 - Ease(start, start + span, t)), angle, origin, scale, flip, 0);
        }
        if (t < 18) return;
        foreach (Chip chip in chips)
        {
            int id = chip.Index + (mirror < 0 ? 59 : 0);
            float seed = (id * 73 % 101) / 101f;
            float depth = chip.Center.Y / tex.Height;
            float freeze = key == "LunarMask" ? 164 : key == "AstralBody" ? 52 :
                key == "ShoulderMoon" ? 97 : 20;
            freeze += (1 - depth) * (key == "LunarMask" ? 36 : 88) + seed * 12;
            float cast = Ease(freeze, freeze + 18, t);
            if (cast <= 0) continue;
            float split = start + span * (.58f * (1 - depth) + .42f * seed);
            float age = Max(0, t - split);
            float life = 1 - Ease(36, 81, age);
            if (life <= 0) continue;
            Vector2 delta = (chip.Center - pivot) * scale;
            delta.X *= mirror;
            Vector2 local = delta.RotatedBy(angle);
            Vector2 radial = local.SafeNormalize(Dir(id * 2.4f));
            Vector2 pos = center + local + radial * (Ease(split - 58, split, t) * (3 + 5 * seed));
            float spin = angle;
            if (age > 0)
            {
                // Сначала камень отрывается от трещины, затем набирает скорость падения.
                float sign = id % 2 == 0 ? 1 : -1;
                Vector2 velocity = radial * (1.2f + seed) + new Vector2(sign * 1.36f, -2.35f);
                pos += velocity * age + Vector2.UnitY * (.057f * age * age);
                spin += sign * age * (.017f + seed * .04f);
                if (id % 3 == 0)
                    Line(b, pos, pos - (velocity + Vector2.UnitY * (.114f * age)) * 3, 2, Pearl * (life * .64f));
            }
            var src = chip.Source;
            float heat = 1 - Ease(freeze + 14, freeze + 33, t);
            b.Draw(stoneAtlas, pos, src, White * (cast * life), spin, new Vector2(src.Width, src.Height) * .5f,
                scale * (.32f + .68f * life), flip, 0);
            if (heat > 0 && cast > 0)
                b.Draw(stoneAtlas, pos, src, Shine(Ice, heat * cast * .59f), spin,
                    new Vector2(src.Width, src.Height) * .5f, scale, flip, 0);
        }
    }

    private static void StoneArm(SpriteBatch b, Vector2 c, int t, int d)
    {
        float rise = Ease(0, 67, t);
        Vector2 shoulder = c + new Vector2(d * 60, -40);
        Vector2 elbow = c + new Vector2(d * (101 + 8 * rise), 21 - rise * 17);
        Vector2 hand = c + new Vector2(d * (106 + 27 * rise), 33 - 78 * rise);
        void Plate(Vector2 a, Vector2 z, int at)
        {
            Vector2 v = z - a;
            Petrify(b, "ArmMoon", t, (a + z) / 2, new Vector2(10, 20),
                new Vector2(1.86f, (v.Length() + 10) / 34), v.ToRotation() - MathHelper.PiOver2, d, at, 108);
        }
        Plate(shoulder, elbow, 433 + d * 22);
        Plate(elbow, hand, 355 + d * 36);
        Petrify(b, "ShoulderMoon", t, shoulder, new Vector2(21, 17), new Vector2(2), d * -.09f, d, 476 + d * 20, 112);
        Petrify(b, "FistMoon", t, hand, new Vector2(9), new Vector2(1.92f), .18f * d, d, 292 + d * 22, 107);
    }

    private static void Statue(SpriteBatch b, Vector2 c, int t)
    {
        PrepareStone(b);
        for (int d = -1; d <= 1; d += 2)
            Petrify(b, "MantleMoon", t, c + new Vector2(44 * d, -40), new Vector2(14, 8),
                new Vector2(2), -d * (.12f + .22f * Ease(0, 94, t)), d, 227 + d * 22, 340);
        Petrify(b, "AstralBody", t, c, new Vector2(46, 46), new Vector2(2), 0, 1, 485, 288);
        StoneArm(b, c, t, -1);
        StoneArm(b, c, t, 1);
        Vector2 face = c - Vector2.UnitY * (86 + 16 * Ease(590, 790, t));
        Petrify(b, "LunarMask", t, face, new Vector2(30, 30), new Vector2(2), .09f * Ease(65, 196, t), 1, 680, 138);
    }
}

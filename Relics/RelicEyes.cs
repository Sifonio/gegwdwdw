using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using static gegwdwdw.RelicBalance;

namespace gegwdwdw;

public sealed partial class RelicPlayer
{
    private static readonly Dictionary<(Texture2D, int), Rectangle[]> irises = new();
    internal static void ClearEyeCache() => irises.Clear();

    private static Texture2D SkinTexture(int skin, int layer)
    {
        var textures = TextureAssets.Players;
        return textures != null && (uint)skin < textures.GetLength(0) && layer < textures.GetLength(1)
            && textures[skin, layer] is { IsLoaded: true } asset ? asset.Value : null;
    }

    private Texture2D HelmetTexture() => Player.head > 0 && Player.head < TextureAssets.ArmorHead.Length
        && TextureAssets.ArmorHead[Player.head] is { IsLoaded: true } helmet ? helmet.Value : null;

    // На ленте глаз могут присутствовать две радужки. Нужна граница ближней,
    // до отражения это первая группа непрозрачных столбцов, а не середина между глазами.
    private static Rectangle IrisBounds(Color[] data, int width, int height, int row)
    {
        int left = width, right = 0, top = height, bottom = 0;
        for (int x = 0; x < width; x++)
        {
            bool found = false;
            for (int y = 0; y < height; y++)
            {
                if (data[(row * height + y) * width + x].A < 128) continue;
                left = Math.Min(x, left);
                right = x + 1;
                top = Math.Min(top, y);
                bottom = Math.Max(bottom, y + 1);
                found = true;
            }
            if (!found && left < width) break;
        }
        if (right <= left || right - left > 8 || bottom - top > 8) return Rectangle.Empty;
        return new Rectangle(left, top, right - left, bottom - top);
    }

    private static Rectangle[] IrisFrames(Texture2D tex, int height)
    {
        if (irises.TryGetValue((tex, height), out var saved)) return saved;
        var result = Array.Empty<Rectangle>();
        if (tex.Format == SurfaceFormat.Color && height > 0 && tex.Width <= 128 && tex.Height <= 4096)
        {
            var data = new Color[tex.Width * tex.Height];
            try
            {
                tex.GetData(data);
                result = new Rectangle[tex.Height / height];
                for (int row = 0; row < result.Length; row++)
                    result[row] = IrisBounds(data, tex.Width, height, row);
            }
            catch (Exception ex) when (ex is NotSupportedException or InvalidOperationException or ArgumentException)
            {
                // На устройствах без чтения текстур используем координаты обычного лица.
            }
        }
        irises[(tex, height)] = result;
        return result;
    }

    private bool LocateEye(List<DrawData> q, Vector2 center, int skin, out Vector2 eye, out int height)
    {
        eye = HeadAnchor(center) + Offset(3, -10);
        height = 2;
        if (EchoHelmet)
        {
            // EchoHood скрывает лицо, оба глаза находятся непосредственно на ленте шлема.
            if (FindSprite(q, HelmetTexture(), out var hood, out var src) && src.Width == 40 && src.Height == 56)
                eye = OnSprite(hood, src, new Vector2(23, Raised(FrameRow(src)) ? 19 : 21));
            return true;
        }

        if (FindSprite(q, SkinTexture(skin, 2), out var part, out var rect) && rect.Height > 0)
        {
            var frames = IrisFrames(part.texture, rect.Height);
            int row = FrameRow(rect);
            if ((uint)row < frames.Length)
            {
                var iris = frames[row];
                if (iris.IsEmpty) return false;
                Vector2 local = new(iris.X - rect.X + iris.Width * .5f, iris.Y + iris.Height * .5f);
                eye = OnSprite(part, rect, local);
                height = iris.Height >= 4 ? 4 : 2;
                return true;
            }
            if (rect.Width == 40 && rect.Height == 56)
                eye = OnSprite(part, rect, new Vector2(23, Raised(row) ? 18 : 20));
            return true;
        }
        // Не накладываем младшую линзу на глухой шлем или закрытое в момент моргания веко.
        return false;
    }

    // Короткая история перемещения задаёт изгиб шлейфа при торможении, прыжке и падении.
    // Данные принадлежат конкретному игроку. На смене стороны или при телепорте начинаем заново.
    private Vector2[] trailPoints;
    private int trailSize, trailFacing;
    private float trailGravity;
    private void ResetTrail() => trailSize = 0;

    private void UpdateTrail()
    {
        if (Select(visible, Branch.Glass) is not (Relic.GlassOculus or Relic.AbsentCrown))
        {
            ResetTrail();
            return;
        }
        trailPoints ??= new Vector2[9];
        Vector2 now = Player.Center;
        if (trailFacing != Player.direction || trailGravity != Player.gravDir
            || (trailSize > 0 && Vector2.DistanceSquared(now, trailPoints[0]) > 48 * 48))
            ResetTrail();
        trailGravity = Player.gravDir;
        trailFacing = Player.direction;
        trailSize = Math.Min(trailSize + 1, trailPoints.Length);
        for (int i = trailSize - 1; i > 0; i--) trailPoints[i] = trailPoints[i-1];
        trailPoints[0] = now;
    }

    private Vector2 PastOffset(float u)
    {
        if (trailSize < 2) return Vector2.Zero;
        float age = (trailSize - 1) * u;
        int i = Math.Min((int)age, trailSize - 2);
        return Vector2.Lerp(trailPoints[i], trailPoints[i+1], age - i) - trailPoints[0];
    }

    private void EyeFlame(List<DrawData> q, Vector2 eye, int tick, Relic item)
    {
        int dye = Dyes[(int)item];
        bool crown = item == Relic.AbsentCrown;
        Color white = crown ? new Color(255,244,197) : new Color(221,252,255);
        Color core = crown ? new Color(255,193,85) : new Color(69,227,252);
        Color rim = crown ? new Color(211,55,101) : new Color(65,125,160);
        Color haze = new Color(core.R, core.G, core.B, (byte)0);
        float speed = Math.Min(1, Player.velocity.Length() / 7f);
        int count = 10 + (int)(speed * 9);
        float length = (crown ? 21 : 18) + speed * 16;
        Vector2 last = eye;
        for (int i = 0; i <= count; i++)
        {
            float u = (float)i / count;
            float wave = tick * .14f - u * 6.4f;
            Vector2 history = PastOffset(u);
            float lag = Math.Clamp(-history.X * Player.direction * .14f, -4*u, 4*u);
            float rise = Math.Clamp(history.Y * Player.gravDir * .42f, -18*u, 18*u);
            float curl = (-5 + 2.4f*MathF.Sin(wave) + 1.2f*MathF.Sin(.53f*wave)) * u;
            Vector2 p = eye + Offset(-MathF.Round((length*u + lag) * .5f)*2,
                MathF.Round((curl + rise) * .5f)*2);
            if (i > 0 && p == last) continue;
            float fade = 1 - u*u;
            // Заполняем ступени при резкой смене направления, не оставляя разрывов.
            int steps = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(last, p) / 2.9f));
            for (int k = 1; k <= steps; k++)
            {
                Vector2 bit = Vector2.Lerp(last, p, k / (float)steps);
                if (i > 0)
                {
                    Pixel(q, bit, 4, u < .52f ? 6 : 4, haze * (.22f * fade), dye);
                    Pixel(q, bit + Offset(0, -2), 2, 2, rim * (.68f * fade), dye);
                }
                Color color = u < .35f ? Color.Lerp(white, core, u / .35f)
                    : Color.Lerp(core, rim, (u - .35f) / .65f);
                Pixel(q, bit, 2, 2, color * fade, dye);
            }
            if (u > .38f && (tick / 3 - i) % 8 == 0)
                Pixel(q, p + Offset(0, -4), 2, 2, core * (.65f * fade), dye);
            last = p;
        }
    }

    // У младших предметов градиент умещается в самой радужке. У старших только шлейф.
    private void EyesAndLenses(List<DrawData> q, Vector2 center, int skin, int tick)
    {
        Relic item = Select(visible, Branch.Glass);
        if (item == Relic.None) return;
        bool found = LocateEye(q, center, skin, out Vector2 eye, out int height);
        if (item is Relic.GlassOculus or Relic.AbsentCrown)
        {
            EyeFlame(q, eye, tick, item);
            return;
        }
        if (!found) return;
        bool prism = item == Relic.PrismLens;
        Color high = prism ? new Color(143,248,255) : new Color(183,255,247);
        Color mid = prism ? new Color(131,127,254) : new Color(53,211,219);
        Color low = prism ? new Color(238,117,206) : new Color(36,91,157);
        float glint = .24f * (1 + MathF.Sin(tick * .073f));
        high = Color.Lerp(high, Color.White, glint);
        int dye = Dyes[(int)item];
        for (int y = 0; y < height; y++)
        {
            float u = y / (height - 1f);
            Color tint = u < .5f ? Color.Lerp(high, mid, 2*u) : Color.Lerp(mid, low, 2*u-1);
            Vector2 line = eye + Offset(0, y + .5f - height * .5f).RotatedBy(Player.headRotation);
            q.Add(new DrawData(TextureAssets.MagicPixel.Value, line, new Rectangle(0,0,1,1),
                tint, Player.headRotation, new Vector2(.5f), new Vector2(2,1), SpriteEffects.None, 0) { shader = dye });
        }
    }

    // Один оборот за 2,4 секунды. За головой и перед ней выводим разные половины одной орбиты.
    private void Daggers(List<DrawData> q, Vector2 center, SpriteEffects flip, int tick, bool front)
    {
        Relic item = Select(visible, Branch.Glass);
        if (item is not (Relic.GlassOculus or Relic.AbsentCrown)) return;
        bool crown = item == Relic.AbsentCrown;
        Vector2 hub = HeadAnchor(center) + Offset(0, crown ? -23 : -22);
        for (int i = 0; i < 3; i++)
        {
            float t = (tick % 144 + 48*i) * (MathHelper.TwoPi / 144f);
            float side = MathF.Cos(t), depth = MathF.Sin(t);
            if (front != (depth >= 0)) continue;
            Vector2 at = hub + new Vector2((crown ? 21 : 18) * side, 4 * depth * Player.gravDir);
            float angle = -.16f * side * Player.gravDir;
            Wear(q, crown ? Trim.SunBlade : Trim.IceBlade, tick / 5 + i*2, at,
                flip, item, Color.White, angle, .84f + .16f * depth);
        }
    }
}

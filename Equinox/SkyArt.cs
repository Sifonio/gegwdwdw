using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using ReLogic.Content;
using static System.MathF;
using static gegwdwdw.Equinox.Pattern;

namespace gegwdwdw.Equinox;

// Все точки передаются в экранных координатах. Не меняем Begin/End текущего
// SpriteBatch, поэтому чужие слои, карты и фильтры продолжают работать штатно.
internal static partial class SkyArt
{
    internal static readonly Color Gold = new(255, 183, 63), Ice = new(65, 213, 255),
        Lilac = new(158, 130, 255), Pearl = new(255, 246, 202);
    private const float Tau = MathHelper.TwoPi;
    private static readonly Color White = Color.White;
    private const string Root = "gegwdwdw/Equinox/Art/";
    // Сохраняем ссылки на ресурсы мода, чтобы не искать их для каждой искры.
    private static readonly Dictionary<string, Asset<Texture2D>> sprites = new();
    private static Texture2D Get(string name)
    {
        if (!sprites.TryGetValue(name, out var asset))
            sprites[name] = asset = ModContent.Request<Texture2D>(Root + name, AssetRequestMode.ImmediateLoad);
        return asset.Value;
    }

    internal static void Sprite(SpriteBatch b, string name, Vector2 center, Color tint,
        float scale = 2f, float angle = 0f, int mirror = 1, Vector2? pivot = null)
    {
        if (scale <= .001f) return;
        Texture2D tex = Get(name);
        Vector2 origin = pivot ?? tex.Size() / 2f;
        if (mirror < 0) origin.X = tex.Width - origin.X;
        b.Draw(tex, center, null, tint, angle, origin, scale,
            mirror < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
    }

    internal static void Line(SpriteBatch b, Vector2 start, Vector2 end, float width, Color color)
    {
        Vector2 dif = end - start;
        if (width <= 0f || dif.LengthSquared() < .001f) return;
        b.Draw(TextureAssets.MagicPixel.Value, start, new Rectangle(0, 0, 1, 1), color, dif.ToRotation(),
            new Vector2(0, .5f), new Vector2(dif.Length(), width), SpriteEffects.None, 0);
    }

    // Для световых штрихов на однотонном MagicPixel.
    internal static Color Shine(Color c, float strength) => new Color(c.R, c.G, c.B, (byte)0) * strength;

    internal static Vector2 Dir(float angle) => new(Cos(angle), Sin(angle));

    internal static void Star(SpriteBatch b, Vector2 pos, float r, Color c, float opacity = 1)
    {
        if (opacity <= .01f || r < .1f) return;
        Glow(b, pos, r * 2.25f, c, .47f * opacity);
        if (r >= 7)
        {
            Line(b, pos - Vector2.UnitX * r * .8f, pos + Vector2.UnitX * r * .8f, 4, Shadow * (.46f * opacity));
            Line(b, pos - Vector2.UnitY * r, pos + Vector2.UnitY * r, 4, Shadow * (.46f * opacity));
        }
        Line(b, pos - Vector2.UnitX * r * .77f, pos + Vector2.UnitX * r * .77f, 2, c * opacity);
        Line(b, pos - Vector2.UnitY * r, pos + Vector2.UnitY * r, 2, c * opacity);
        Line(b, pos - Vector2.UnitY * 2, pos + Vector2.UnitY * 2, 4, White * opacity);
    }

    // Разомкнутые астролябии за маской и глазом. Длинные риски отмечают четверти.
    internal static void Orbit(SpriteBatch b, Vector2 center, float r, float rot, Color ink,
        float opacity, int count = 64, float squash = 1f)
    {
        Vector2 point(float angle) => center + Dir(angle) * new Vector2(r, r * squash);
        for (int j = 0; j < count; j++)
        {
            float a = rot + Tau * j / count;
            Vector2 v = point(a), tip = (v - center).SafeNormalize(Vector2.UnitY);
            if (j % (count / 4) != 0)
                Line(b, v, point(a + Tau / count), 1.65f, ink * opacity);
            if (j % 4 == 0) Line(b, v - tip * 4, v + tip * 4, 2, ink * opacity);
            if (j % (count / 4) == 0) Star(b, v, 9f, ink, opacity);
        }
    }

    // Волокна от сложенных ладоней к центру обряда. Без хитбокса и без урона.
    private static void Thread(SpriteBatch b, Vector2 a, Vector2 c, Color tint, float t, float fade)
    {
        Vector2 prev = a;
        for (int k = 1; k <= 28; k++)
        {
            float u = k / 28f;
            Vector2 next = Vector2.Lerp(a, c, u) + Vector2.UnitY * (Sin(u * PI) *
                (-58f + 13f * Sin(u * 9f + t * .1f)));
            Line(b, prev, next, 4f, Shine(tint, .36f * fade));
            Line(b, prev, next, 1.5f, Color.Lerp(tint, White, .37f) * fade);
            if ((k + (int)(28 - t / 2) % 14) % 14 == 0) Star(b, next, 6, tint, fade);
            prev = next;
        }
    }

    private static void Twins(SpriteBatch b, Vector2 c, int t)
    {
        float rise = Ease(0, Open + 4, t);
        float fade = rise * (1 - Ease(Close, Duration(Move.Rite), t));
        float full = Ease(10, RiteFirst, t);
        Vector2 orb = c - Vector2.UnitY * 183;
        for (int d = -1; d <= 1; d += 2)
        {
            Color tone = d < 0 ? Gold : Lilac;
            Vector2 q = c + new Vector2(d * (158 + 150 * rise), 8 * Sin(.062f * t) + 22);
            Glow(b, q, 202f, tone, .57f * fade);
            Orbit(b, q, 90, t * .012f * d, tone, fade * .56f, 40);
            Sprite(b, d < 0 ? "DawnEcho" : "DuskEcho", q, White * (.73f * fade),
                1.76f, 0f, -d, new Vector2(42, 73));
            Vector2 palms = q + new Vector2(-d * 46, -30);
            Star(b, palms, 18f, tone, fade);
            Thread(b, palms, orb, tone, t, fade);
        }
        int since = t >= RiteSecond ? t - RiteSecond : t - RiteFirst;
        if (since >= 0 && since < 24) Burst(b, orb, Ease(0, 24, since), Pearl, 154);
        float size = (22 + 41 * full + 3 * Sin(t * .17f)) * fade;
        Glow(b, orb, 3 * size, Lilac, fade);
        Orbit(b, orb, size, t * .027f, Pearl, fade, 40);
        Sprite(b, "Balance", orb, White * fade, size / 22f, t * .039f);
        for (int k = 0; k < 18; k++)
        {
            float distance = (k * .373f - t * .009f + 4f) % 1;
            Vector2 p = orb + Dir(k * 2.4f + .028f * t) * (size + distance * 102f);
            Star(b, p, 5f, k % 2 == 0 ? Lilac : Gold, fade * (1 - distance));
        }
    }

    private static void Limb(SpriteBatch b, Vector2 a, Vector2 z, string plate, float alpha)
    {
        Vector2 v = z - a;
        // Одна непрерывная пластина на кость, постоянная ширина даже на замахе.
        if (v.LengthSquared() < 1) return;
        Texture2D tex = Get(plate);
        b.Draw(tex, (a + z) / 2, null, White * alpha, v.ToRotation() - MathHelper.PiOver2,
            tex.Size() / 2f, new Vector2(1.86f, (v.Length() + 10f) / 34f), SpriteEffects.None, 0f);
    }

    // Локти, наплечники и руки следуют за рукоятью. Острия в таране совпадают
    // с направлением отрезков в AstralStrike.Segment.
    private static void Arm(SpriteBatch b, Aster boss, Vector2 c, int d, float dark, float alpha)
    {
        int t = boss.Tick;
        bool ascent = boss.Act == Move.Ascend;
        string part = dark > .54f ? "Moon" : d < 0 ? "Night" : "Sun";
        Vector2 shoulder = c + new Vector2(60 * d, -40);
        Vector2 hand = c + (boss.Hand(d) - boss.NPC.Center);
        Vector2 elbow = (shoulder + hand) * .5f + new Vector2(d * (18 + 14 * boss.Cast), 27 - 8 * boss.Pose);
        Limb(b, shoulder, elbow, "Arm" + part, alpha);
        Limb(b, elbow, hand, "Arm" + part, alpha);
        Sprite(b, "Shoulder" + part, shoulder, White * alpha, 2, (hand.Y - c.Y) * .002f * d, d);

        if (boss.Phase < 4 || ascent)
        {
            float presence = d < 0 ? 1f : boss.TwinBlades ? 1f : 0f;
            if (boss.Act == Move.Split && d > 0) presence *= Ease(4, 55, t);
            if (ascent) presence *= 1f - Ease(51, 65, t);
            float tilt = -d * (.13f + .055f * Cos(t * .069f));
            float throwWeight = boss.Pose;
            float angle = MathHelper.Lerp(tilt, boss.WeaponAngle, throwWeight);
            if (boss.Act is Move.Rite or Move.Sun or Move.Gaze or Move.Ascend)
                angle = MathHelper.Lerp(tilt, d * (ascent ? .48f : .39f), boss.Cast);
            if (presence > 0)
            {
                Color tone = d < 0 ? Gold : Ice;
                Vector2 v = Dir(angle - MathHelper.PiOver2);
                Vector2 point = hand + v * BladeTip;
                float flash = Max(0, boss.Throw(d));
                if (boss.Dashing)
                    Line(b, hand - v * 36, point, 16, Shine(tone, .82f));
                Sprite(b, d < 0 ? "Flare" : "Tide", hand, White * alpha * presence, 1.85f,
                    angle, 1, new Vector2(19, 113));
                Star(b, point, 9 + 6 * throwWeight + flash * 11, tone, alpha * presence);
                if (flash > 0) Glow(b, hand, 96, tone, flash * .94f);
            }
            if (ascent && t >= 50 && t < 142)
            {
                // Каждый осколок стартует со своей части древка и по спирали
                // уходит к медальону. Первая половина клинка рассыпается чуть раньше.
                for (int j = 0; j <= 22; j++)
                {
                    float f = Ease(51 + j * .58f, 112 + j, t);
                    Vector2 pos = hand + Dir(angle - MathHelper.PiOver2) * (195 - j * 15);
                    Vector2 at = Vector2.Lerp(pos, c, f) + Dir(j * 2.4f + d * f * 6) * (76 * Sin(f * PI));
                    Star(b, at, 11 * (1 - f), d < 0 ? Gold : Ice, (1 - f) * .95f);
                }
            }
        }
        Sprite(b, "Fist" + part, hand, White * alpha, 1.92f, .18f * d, d);
        if (boss.Phase == 4)
        {
            float pulse = Max(0, boss.Throw(d));
            Glow(b, hand, 72 + 52 * pulse, Ice, (.59f + .38f * pulse) * dark * alpha);
            if (pulse > 0) Star(b, hand, 25 * pulse, Pearl, pulse);
        }
    }

    private static void Absorb(SpriteBatch b, Vector2 c, int t)
    {
        float f = Ease(63, 144, t);
        Vector2 chest = c - Vector2.UnitY * 10;
        Vector2 orb = chest + new Vector2(-232f * (1 - f), -115f * (1 - f) - 48f * Sin(f * PI));
        float fade = Ease(22, 72, t) * (1 - Ease(135, 147, t));
        float size = 73 - 50 * f;
        Glow(b, orb, size * 3, Ice, .9f * fade);
        if (fade > 0)
        {
            for (int i = 0; i < 10; i++)
            {
                float u = (t * .015f + i * .1f) % 1;
                Vector2 v = Vector2.Lerp(orb, chest, u);
                v.Y -= Sin(PI * u) * 41;
                Star(b, v, 4 + 4 * u, Ice, Sin(PI * u) * fade);
            }
            Sprite(b, "Moon", orb, White * fade, size / 15f);
            Orbit(b, orb, size * 1.36f, t * .033f, Ice, fade, 56);
        }
        if (t >= 138 && t <= 189)
        {
            float k = Ease(138, 189, t);
            Orbit(b, c, 38 + k * 382, 0, Ice, 1 - k, 96);
            Glow(b, c, 360 * (1 - k), Ice, 1 - k);
        }
    }

    internal static void DrawBoss(SpriteBatch b, Vector2 c, Aster boss)
    {
        int t = boss.Tick;
        if (boss.Act == Move.Requiem)
        {
            DrawRequiem(b, c, t);
            return;
        }
        if (boss.Act == Move.Exit && boss.Phase == 4 && boss.NPC.life <= 1) return;
        bool ascend = boss.Act == Move.Ascend;
        float dark = ascend ? Ease(78, 148, t) : boss.Phase == 4 ? 1 : 0;
        float alpha = boss.Act == Move.Exit ? 1f - Ease(0, 71, t) :
            boss.Act == Move.Enter ? .36f + .64f * Ease(0, 27, t) : 1f;
        float time = Main.GlobalTimeWrappedHourly;
        float lean = Math.Clamp(boss.NPC.velocity.X * .004f, -.10f, .10f);
        Color halo = Color.Lerp(Gold, Ice, dark);
        Vector2 ring = c - Vector2.UnitY * 34;
        Halo(b, ring, boss, halo, time, alpha);
        Comets(b, ring, time * 1.44f, 193 + boss.Cast * 22, -.41f, halo, Lilac, .81f * alpha);
        if (boss.Act == Move.Rite) Twins(b, c, t);
        if (boss.Act == Move.Ram) DashPath(b, c, boss);
        if (boss.Act is Move.Arrival or Move.Split && t < 43)
            Burst(b, c, Ease(0, 43, t), boss.Act == Move.Split ? Ice : Gold, 290);
        for (int d = -1; d <= 1; d += 2)
        {
            Streamer(b, boss, c, time, d, dark, alpha);
            Vector2 root = c + new Vector2(44 * d, -40);
            float wave = lean * 3.2f - d * (.102f + .064f * Sin(time * 3f + d) + boss.Cast * .16f);
            if (boss.Dashing) wave += boss.Direction.X * .47f;
            Sprite(b, d < 0 ? "MantleNight" : "MantleSun", root, White * alpha,
                2, wave, d, new Vector2(14, 8));
            if (dark > 0) Sprite(b, "MantleMoon", root, White * dark * alpha, 2, wave, d, new Vector2(14, 8));
        }
        Sprite(b, "Regalia", c, White * alpha, 2, lean, 1, new Vector2(46, 46));
        if (dark > 0) Sprite(b, "AstralBody", c, White * alpha * dark, 2, lean, 1, new Vector2(46, 46));
        // Перекрещенная рука идёт поверх противоположного наплечника.
        int front = boss.Act == Move.Ram && boss.Direction.X > 0f ? -1 : 1;
        Arm(b, boss, c, -front, dark, alpha);
        Arm(b, boss, c, front, dark, alpha);
        Vector2 head = c + new Vector2(lean * 73, -86 + Sin(time * 3) * 3f);
        Sprite(b, "Mask", head, White * alpha, 2, lean, 1, new Vector2(30, 30));
        if (dark > 0) Sprite(b, "LunarMask", head, White * alpha * dark, 2, lean, 1, new Vector2(30, 30));
        Vector2 chest = c - Vector2.UnitY * 10;
        Glow(b, chest, 103, halo, alpha * .66f);
        float moon = ascend ? Ease(114, 147, t) : dark;
        if (moon < 1) Sprite(b, "Balance", chest, White * alpha * (1 - moon), 2, time * .31f);
        if (moon > 0) Sprite(b, "Moon", chest, White * alpha * moon);
        if (ascend) Absorb(b, c, t);
    }
    internal static void DrawEye(SpriteBatch b, Vector2 c, Aster boss)
    {
        int t = boss.Tick;
        float time = Main.GlobalTimeWrappedHourly;
        float open = boss.Act == Move.Rite && boss.Phase == 2
            ? Ease(Open - 17, Open, t) * (1 - Ease(Close, Close + 15, t)) : 0;
        bool gaze = boss.Act == Move.Gaze;
        float focus = gaze ? Ease(0, GazeFire, t) * (1 - Ease(GazeFire + BeamWarn + BeamLife - 1, Duration(Move.Gaze), t)) : 0;
        bool sun = boss.Act == Move.Sun;
        if (boss.Protected)
        {
            // Движущиеся к медальону золотые искры показывают, кто даёт защиту.
            Vector2 link = boss.NPC.Center - boss.Eye.Center - Vector2.UnitY * 10;
            for (int j = 0; j < 5; j++)
            {
                float u = (j * .2f + time * .58f) % 1;
                Star(b, c + link * u, 6, Gold, .85f * Sin(u * PI));
            }
        }
        if (sun)
        {
            float power = Ease(0, SunOn, t) * (1 - Ease(SunOff, Duration(Move.Sun), t));
            Glow(b, c, 286, Gold, power * .67f);
            Sprite(b, "Zenith", c, White * power, 2.12f * power, time * .24f);
            Orbit(b, c, 128 * power, time, Pearl, power, 56);
        }
        if (sun && t >= SunOn && t < SunOn + 26) Burst(b, c, Ease(SunOn, SunOn + 26, t), Gold, 230);
        float wing = Sin(time * 5.2f) * .19f - .29f * boss.Cast;
        for (int d = -1; d <= 1; d += 2)
        {
            Vector2 root = c + new Vector2(d * 25, 1);
            // Нижние перья запаздывают относительно основного взмаха.
            float lag = Sin(time * 5.2f - .82f) * .19f + .42f - .12f * boss.Cast;
            Sprite(b, "Plume", root + Vector2.UnitY * 7, Color.Lerp(Gold, Lilac, .28f) * .83f,
                1.16f, d * lag, d, new Vector2(8, 43));
            Sprite(b, "Plume", root, White, 1.49f + .18f * boss.Cast, d * wing, d, new Vector2(8, 43));
        }
        Color tone = boss.Exposed ? Ice : Gold;
        Glow(b, c, 119f, tone, .54f);
        Sprite(b, "Iris", c, White, 1.8f);
        for (int d = -1; d <= 1; d += 2)
        {
            float a = time * .62f + d * MathHelper.PiOver2;
            float r = 65 + 9 * open + 8 * focus;
            Arc(b, c, r, a, 1.1f, 12, 3.5f, Shadow * .64f);
            Arc(b, c, r, a, 1.1f, 12, 1.5f, tone * .87f);
            Star(b, c + Dir(a) * r, 7, tone);
        }
        // Золотая печать раскрывается четырьмя сегментами. Бирюзовый цвет
        // появляется только в те тики, когда урон действительно проходит.
        for (int k = 0; k < 4; k++)
        {
            float a = k * PI / 2 + time * .35f;
            float r = 53 + 17 * open + 8 * focus;
            float length = .71f - open * .34f;
            Arc(b, c, r, a - length, length * 2, 10, 3f, tone * .93f);
            Star(b, c + Dir(a) * r, 7 + open * 3, tone);
        }
        if (boss.Exposed)
        {
            float remaining = (Close - t) / (float)(Close - Open);
            Vector2 start = c + new Vector2(-45, 84);
            Line(b, start, start + Vector2.UnitX * 90, 8, Shadow);
            Line(b, start, start + Vector2.UnitX * (90 * remaining), 4, Ice);
            if (t < Open + 18) Burst(b, c, Ease(Open, Open + 18, t), Ice, 106);
        }
        else
        {
            float seal = (1 - open) * (1 - focus);
            for (int d = -1; d <= 1; d += 2)
            {
                Vector2 v = new(0, d * (5 + 22 * (1 - seal)));
                Vector2 n = new(22, 0);
                Line(b, c - n, c + v, 4, Shadow * seal);
                Line(b, c + n, c + v, 4, Shadow * seal);
                Line(b, c - n, c + v, 2, Pearl * seal);
                Line(b, c + n, c + v, 2, Pearl * seal);
            }
            if (gaze && t < GazeFire) Star(b, c, 10f + 7 * focus, Pearl, focus * .75f);
        }
    }

    internal static void Lock(SpriteBatch b, int x, int y)
    {
        Vector2 pos = new(x, y + SpiritMeter.Height / 2);
        Line(b, pos - new Vector2(0, 47), pos + new Vector2(0, 47), 16, Color.Black * .48f);
        Glow(b, pos, 41, Gold, .58f);
        Sprite(b, "Lock", pos, White, 1f);
    }
}

public sealed partial class Aster
{
    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (NPC.IsABestiaryIconDummy) return true;
        SkyArt.DrawBoss(spriteBatch, NPC.Center - screenPos, this);
        return false;
    }
}

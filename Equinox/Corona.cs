using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Localization;
using static System.MathF;
using static gegwdwdw.Equinox.Pattern;

namespace gegwdwdw.Equinox;

internal static partial class SkyArt
{
    internal static readonly Color Shadow = new(25, 16, 49);

    internal static void Arc(SpriteBatch b, Vector2 c, float r, float start, float sweep,
        int segments, float width, Color color)
    {
        if (Abs(sweep) < .001f || r < .01f) return;
        Vector2 a = c + Dir(start) * r;
        for (int i = 1; i <= segments; i++)
        {
            Vector2 z = c + Dir(start + sweep * i / segments) * r;
            Line(b, a, z, width, color);
            a = z;
        }
    }

    internal static void Chevron(SpriteBatch b, Vector2 at, Vector2 axis, float size, Color ink)
    {
        Vector2 tail = at - axis * size, n = new Vector2(-axis.Y, axis.X) * (size * .72f);
        Line(b, tail + n, at, 2.2f, ink);
        Line(b, tail - n, at, 2.2f, ink);
    }

    // Короткое кольцо и расходящиеся искры без порождения игровых объектов.
    internal static void Burst(SpriteBatch b, Vector2 c, float k, Color ink, float radius)
    {
        if (k >= 1) return;
        float r = radius * (.15f + k * .85f);
        Glow(b, c, radius * (1 - k), ink, .72f * (1 - k));
        Arc(b, c, r, 0, Tau, 32, 1 + 3 * (1 - k), ink * ((1 - k) * .8f));
        for (int i = 0; i < 12; i++)
        {
            Vector2 axis = Dir(i * Tau / 12 + .31f);
            Vector2 v = c + axis * (r * (i % 2 == 0 ? 1.15f : .79f));
            Line(b, v, v + axis * (radius * .27f * (1 - k)), 2, Pearl * (1 - k));
        }
    }

    private static void Halo(SpriteBatch b, Vector2 c, Aster boss, Color ink, float time, float alpha)
    {
        float cast = boss.Cast;
        float radius = 139 + 20 * cast + 3f * Sin(time * 2.7f);
        float angle = time * .37f;
        Glow(b, c, 280, ink, .24f * alpha);
        Orbit(b, c, radius, angle, ink, .66f * alpha, 56);
        Color shade = Color.Lerp(ink, Lilac, .62f);
        for (int i = 0; i < 12; i++)
        {
            float a = i * Tau / 12 - time * .19f;
            float height = (i % 3 == 0 ? 39 : 17) + cast * 31 + 6 * Sin(time * 3 + i * 2);
            Vector2 axis = Dir(a), n = new(-axis.Y, axis.X);
            Vector2 root = c + axis * (radius + 12);
            Vector2 point = root + axis * height;
            Color tone = (i % 3 == 0 ? ink : shade) * (alpha * .69f);
            Arc(b, c, radius + 12, a + .04f, Tau / 12 - .08f, 5, 1.5f, tone);
            Line(b, root + n * 6, point, 1.8f, tone);
            Line(b, root - n * 6, point, 1.8f, tone);
            if (i % 3 == 0) Star(b, point, 7 + 4 * cast, ink, alpha);
        }
        // Два потока пыли подхватывают цвет плаща. Привязка ко времени,
        // а не к номеру кадра атаки, убирает обрыв при смене приёма.
        for (int j = 0; j < 20; j++)
        {
            int side = (j & 1) == 0 ? -1 : 1;
            float u = (time * .45f + j * .38197f) % 1;
            Vector2 v = c + new Vector2(side * (72 + 55 * u + 16 * Sin(j + time * 3)), 181 - 285 * u)
                - boss.NPC.velocity * (u * 3);
            Color tone = side < 0 ? shade : ink;
            float fade = alpha * Sin(u * PI);
            Line(b, v, v + new Vector2(side * -2, 6), 2, tone * fade);
            if (j % 4 == 0) Glow(b, v, 14, tone, fade * .56f);
        }
    }

    private static void DashPath(SpriteBatch b, Vector2 c, Aster boss)
    {
        int t = boss.Tick;
        if (t < AimLock || t >= Brake) return;
        Vector2 v = boss.Direction, n = new(-v.Y, v.X);
        if (!boss.Dashing)
        {
            float k = Ease(AimLock, Launch, t);
            // Проекция прямоугольника тела на нормаль к движению.
            float half = (Abs(n.X) * boss.NPC.width + Abs(n.Y) * boss.NPC.height) * .5f;
            Vector2 end = c + v * (DashSpeed * (Brake - Launch));
            Line(b, c, end, half * 2, Gold * (.05f + k * .06f));
            for (int d = -1; d <= 1; d += 2)
            {
                Color tone = d < 0 ? Gold : Ice;
                Vector2 edge = n * (half * d);
                Line(b, c + edge, end + edge, 4, Shadow * .74f);
                Line(b, c + edge, end + edge, 2, tone);
                Vector2 lane = n * (BladeOffset * d);
                Vector2 tip = end + v * (Grip + BladeTip) + lane;
                Line(b, c + lane, tip, 2, tone * (.55f + k * .38f));
                Chevron(b, tip, v, 17, tone);
            }
            for (int j = 0; j < 8; j++)
                Chevron(b, c + v * (120 + j * 110 + k * 76), v, 14 + k * 8, Pearl * .86f);
            Arc(b, c, 126, v.ToRotation(), Tau * k, 48, 3, Pearl * .83f);
            return;
        }

        int age = t - Launch + 1;
        if (age <= 15) Burst(b, c - v * (age * DashSpeed), Ease(1, 15, age), Gold, 210);
        for (int d = -1; d <= 1; d += 2)
        {
            Color tone = d < 0 ? Gold : Ice;
            Vector2 hand = c + (boss.Hand(d) - boss.NPC.Center);
            for (int i = 0; i < 9 && i < age; i++)
            {
                Vector2 a = hand - v * (i * DashSpeed);
                Vector2 z = a - v * DashSpeed;
                Line(b, a, z, 22 - i * 2, Shine(tone, .52f - i * .06f));
                Line(b, a, z, 4, Shine(Pearl, .72f - i * .08f));
            }
        }
    }

    // Отдельный индикатор нужен и игрокам без комплекта брони духа.
    internal static void SolarTimer(SpriteBatch b, Player player)
    {
        int slot = NPC.FindFirstNPC(Terraria.ModLoader.ModContent.NPCType<Aster>());
        Aster boss = Aster.Find(slot);
        if (boss != null && boss.Act == Move.Requiem && player.Distance(boss.NPC.Center) <= 4000f)
        {
            FinaleTimer(b, boss.Tick);
            return;
        }
        if (boss == null || boss.Act != Move.Sun || boss.Eye == null ||
            boss.Tick >= SunOff || player.Distance(boss.NPC.Center) > Reach) return;
        bool locked = boss.Grounding;
        float value = locked ? (SunOff - boss.Tick) / (float)(SunOff - SunOn) : boss.Tick / (float)SunOn;
        Vector2 c = new(Main.screenWidth * .5f, 49);
        Color tone = locked ? Gold : Pearl;
        Line(b, c - new Vector2(114, 0), c + new Vector2(114, 0), 36, Shadow * .84f);
        Sprite(b, "Lock", c - new Vector2(93, 1), White * (locked ? 1f : .64f), .66f);
        Vector2 left = c + new Vector2(-70, 10);
        Line(b, left, left + Vector2.UnitX * 170, 4, Color.Black * .82f);
        Line(b, left, left + Vector2.UnitX * (170 * value), 3, tone);
        string label = Language.GetTextValue(locked ? "Mods.gegwdwdw.Equinox.SunActive" : "Mods.gegwdwdw.Equinox.SunSoon");
        Utils.DrawBorderString(b, label, c + new Vector2(15, -12), tone, .8f, .5f, 0f);
    }
}

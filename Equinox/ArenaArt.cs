using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static gegwdwdw.Equinox.Pattern;

namespace gegwdwdw.Equinox;

internal static partial class SkyArt
{
    private static Vector2 Rim(Vector2 c, float a) =>
        c + Dir(a) * new Vector2(EclipseArena.RadiusX, EclipseArena.RadiusY);

    private static Vector2 RimNormal(float a) =>
        new Vector2(Cos(a) * EclipseArena.RadiusY, Sin(a) * EclipseArena.RadiusX).SafeNormalize(Vector2.UnitY);

    private static Color RimColor(float a)
    {
        float s = Cos(a);
        return Color.Lerp(Lilac, s < 0 ? new Color(255, 183, 68) : new Color(71, 218, 255),
            Ease(0, .54f, Abs(s)));
    }

    // Четыре крупных и двенадцать малых оправ снаружи игровой области.
    // Декор отделён от кристаллов залпа полой серединой и неподвижным контуром.
    private static void Setting(SpriteBatch b, Vector2 foot, Vector2 n, Color tone,
        float size, float opacity, bool major)
    {
        Vector2 tangent = new(-n.Y, n.X);
        Vector2 core = foot + n * (size * .51f);
        Vector2 peak = foot + n * size;
        Glow(b, core, size * 1.65f, tone, .56f * opacity);
        for (int d = -1; d <= 1; d += 2)
        {
            Vector2 side = core + tangent * (size * .39f * d);
            Line(b, foot, side, 5, Shadow * opacity);
            Line(b, side, peak, 5, Shadow * opacity);
            Line(b, foot, side, 2, tone * opacity);
            Line(b, side, peak, 2, Pearl * opacity);
            if (!major) continue;
            Vector2 wing = foot + tangent * (size * .94f * d) + n * (size * .27f);
            Line(b, side, wing, 4, Shadow * opacity);
            Line(b, side, wing, 1.7f, tone * opacity);
            Line(b, wing, foot + tangent * (size * .63f * d), 1.7f, tone * opacity);
        }
        if (major) Star(b, core, size * .29f, Pearl, opacity);
        else Line(b, core - n * 2, core + n * 2, 2, Pearl * opacity);
    }

    internal static void DrawArena(SpriteBatch b, Aster boss, Vector2 screen)
    {
        if (!boss.ArenaActive) return;
        EclipseArena arena = boss.Arena;
        Vector2 c = arena.Center - screen;
        Player p = Main.LocalPlayer;
        Vector2 local = p.Center - screen;
        float contact = arena.Contains(p.whoAmI) ? arena.Proximity(p) : 0;
        float time = boss.Tick / 60f;
        float open = Ease(0, 29, boss.Tick);
        float release = Ease(RequiemTicks - 32, RequiemTicks, boss.Tick);
        float ornament = open * (1 - release);
        const int steps = 128;
        Vector2 start = Rim(c, 0), prev = start + Vector2.UnitX * (10 + 3 * Sin(-time * 2.2f) + (1 - ornament) * 31);
        for (int i = 1; i <= steps; i++)
        {
            float a = Tau * i / steps;
            Vector2 end = Rim(c, a);
            Vector2 normal = RimNormal(a);
            float near = contact * (1 - Ease(0, 185 * 185, Vector2.DistanceSquared(local, end)));
            float spark = Pow(Max(0, Cos(a * 4 - time * 2.8f)), 12);
            Color tone = RimColor(a);
            Color band = Color.Lerp(tone, White, .15f + .72f * near + .10f * spark);
            // Сама линия никогда не расходится с физической границей. При
            // появлении и исчезновении движется только внешний орнамент.
            Line(b, start, end, 8 + 5 * near, Shadow * .81f);
            Line(b, start, end, 4 + 3 * near, tone * .91f);
            Line(b, start, end, 1.65f + near, Color.Lerp(band, White, .67f));
            float arch = Sin(a * 8);
            float gap = 10 + 12 * arch * arch + 3 * Sin(a * 8 - time * 2.2f);
            Vector2 outer = end + normal * (gap + (1 - ornament) * 31);
            Line(b, prev, outer, 3.8f, Shadow * (.65f * ornament));
            Line(b, prev, outer, 1.75f, band * (.92f * ornament));
            if (i % 4 == 0)
            {
                float width = i % 8 == 0 ? 9 : 5;
                Line(b, end + normal * 3, end + normal * (3 + width), 2f, band * ornament);
            }
            if (i % 8 == 0)
            {
                bool major = i % 32 == 0;
                Setting(b, end + normal * 4, normal, tone, major ? 37 : 19, ornament, major);
            }
            if (near > .12f) Glow(b, end, 49, tone, near * .62f);
            start = end;
            prev = outer;
        }
        // Два потока искр идут по разным сторонам печати навстречу друг другу.
        for (int j = 0; j < 8; j++)
        {
            float a = j * Tau / 8 + ((j & 1) == 0 ? 1 : -1) * time * .47f;
            Vector2 v = Rim(c, a) + RimNormal(a) * 8;
            Star(b, v, 6 + 2 * Sin(j + time * 4), RimColor(a), ornament);
        }
    }
}

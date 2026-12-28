using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;

namespace gegwdwdw;

// Клиентские эффекты фазы. Эти методы отвечают только за звук, свет и графику.

public sealed class PhaseEffects : ModSystem
{
    // Длина вспышки в тиках. Длительность самой способности задаётся отдельно.
    internal const int BurstTicks = 22;
    // Палитра колец и искр. Низкая альфа при ярком RGB создаёт свечение.
    private static readonly Color Ice = new(65, 212, 255, 18);
    private static readonly Color Pearl = new(224, 252, 255, 68);
    private static readonly Color Azure = new(42, 94, 222, 22);

    // Получаем направление по углу в радианах.
    private static Vector2 Unit(float angle) => new(Cos(angle), Sin(angle));

    // При входе частицы летят наружу, при выходе сходятся к центру. Звуки тоже различаются.
    internal static void Burst(Player p, bool entering, bool softExit)
    {
        SoundEngine.PlaySound((entering ? SoundID.Item29 : SoundID.Item8) with
            { Pitch = entering ? .22f : -.25f, Volume = .65f }, p.Center);
        if (softExit) return;
        for (int i = 0; i < 32; ++i)
        {
            Vector2 v = Unit(i * (PI / 16f) + Main.rand.NextFloat(-.06f, .06f));
            float speed = Main.rand.NextFloat(2.2f, 5.2f);
            Vector2 pos = p.Center + v * (entering ? 6f : speed * 10f);
            Dust d = Dust.NewDustPerfect(pos, DustID.TintableDustLighted,
                v * (entering ? speed : -speed), 24, i % 3 == 0 ? Color.White : Color.SkyBlue,
                i % 4 == 0 ? 1.4f : .85f);
            d.noGravity = true;
        }
        Lighting.AddLight(p.Center, .34f, .81f, 1f);
    }

    // Небольшой локальный след во время полёта.
    internal static void Drift(Player p)
    {
        // После вспышки только владелец видит лёгкий след и ориентир для движения.
        if (p.whoAmI != Main.myPlayer) return;
        Lighting.AddLight(p.Center, .06f, .18f, .26f);
        if (Main.GameUpdateCount % 4 != 0) return;
        Vector2 v = Unit((float)(Main.GameUpdateCount % 480) * .17f);
        Dust d = Dust.NewDustPerfect(p.Center + v * 13f, DustID.TintableDustLighted,
            v * .36f - new Vector2(0, .68f), 90, Color.LightCyan, .73f);
        d.noGravity = true;
    }

    // Растягиваем и поворачиваем белый пиксель вдоль отрезка между двумя точками.
    private static void Line(Vector2 a, Vector2 b, float width, Color tint)
    {
        Vector2 delta = b - a;
        if (width <= .05f || delta.LengthSquared() < .001f) return;
        Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, a, new Rectangle(0, 0, 1, 1), tint,
            delta.ToRotation(), new Vector2(0, .5f), new Vector2(delta.Length() + .55f, width),
            SpriteEffects.None, 0f);
    }

    // Два пересекающихся луча и короткое яркое ядро образуют звезду.
    private static void Star(Vector2 p, float length, float rotation, float light)
    {
        Vector2 x = Unit(rotation) * length;
        Vector2 y = new Vector2(-x.Y, x.X) * .56f;
        Line(p - x, p + x, 1.5f, Pearl * light);
        Line(p - y, p + y, 1.25f, Ice * light);
        Line(p - x * .26f, p + x * .26f, 3f, Pearl * light);
    }

    // Время от 0 до 1 управляет радиусом, вращением и затуханием колец.
    private static void Shockwave(Vector2 origin, float time, bool entering)
    {
        // При входе волна расходится от персонажа, при выходе собирается обратно.
        float t = entering ? time : 1f - time;
        float radius = 4f + 58f * (1f - Pow(1f - t, 3f));
        float light = Sqrt(1f - time);
        // Кольца вращаются в разные стороны и имеют разный радиус.
        for (int ring = 0; ring < 2; ring++)
        {
            float spin = (ring == 0 ? 1 : -1) * (t * 1.72f + PI / 8f);
            float r = radius * (ring == 0 ? 1f : .73f);
            for (int i = 0; i < 48; ++i)
            {
                if (i % 8 == 7) continue;
                float angle = spin + i * PI / 24f;
                Vector2 a = origin + Unit(angle) * r;
                Vector2 b = origin + Unit(angle + PI / 24f) * r;
                Line(a, b, 5.8f * light, Azure * (.44f * light));
                Line(a, b, 1.55f * light, (ring == 0 ? Ice : Pearl) * light);
                if (i % 8 == 0) Star(a, 5f * light, angle, light);
            }
        }
        for (int i = 0; i < 12; ++i)
        {
            Vector2 dir = Unit(i * PI / 6f + .27f);
            Vector2 p = origin + dir * (radius * (1.05f + (i % 3) * .18f));
            Line(p, p + dir * (9f * light), 1.3f, Ice * light);
        }
        Star(origin, 31f * (1f - time), PI * .5f, light);
    }

    // Рисуем поверх тайлов. Открываем одну общую партию отрисовки только при наличии эффектов.
    public override void PostDrawTiles()
    {
        if (Main.dedServ || Main.gameMenu) return;
        bool started = false;
        foreach (Player player in Main.ActivePlayers)
        {
            var phase = player.GetModPlayer<PhasePlayer>();
            bool local = player.whoAmI == Main.myPlayer && phase.Clock.Active;
            if (phase.BurstLeft <= 0 && !local) continue;
            if (!started)
            {
                Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
                    DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
                started = true;
            }
            if (phase.BurstLeft > 0)
                Shockwave(phase.BurstCenter - Main.screenPosition, 1f - phase.BurstLeft / (float)BurstTicks, phase.Entering);
            // Три искры помогают владельцу следить за полупрозрачным персонажем.
            if (local)
            {
                Vector2 center = player.Center - Main.screenPosition;
                for (int i = 0; i < 3; i++)
                {
                    float angle = phase.Clock.ActiveLeft * .053f + i * PI * 2f / 3f;
                    Vector2 offset = Unit(angle);
                    offset.Y *= 1.45f;
                    Star(center + offset * 14f, 3.8f, angle, .78f);
                }
            }
        }
        if (started) Main.spriteBatch.End();
    }
}

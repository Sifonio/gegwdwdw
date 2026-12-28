using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;
using static gegwdwdw.RelicArt;
using static gegwdwdw.RelicBalance;

namespace gegwdwdw;

// Динамические мелкие детали. Они добавляются к готовым кадрам, без отдельных боевых объектов.
public sealed partial class RelicPlayer
{
    // Какая реликвия сейчас наносит знаки на цель.
    internal Relic BookSource => Select(equipped, Branch.Book);
    // Короткие сегменты длиной в несколько пикселей используются для зрачка, крыльев мотылька и ядра.
    private static void Pixel(List<DrawData> q, Vector2 at, int w, int h, Color color, int dye = 0)
    {
        q.Add(new DrawData(TextureAssets.MagicPixel.Value, at.Floor(), new Rectangle(0, 0, 1, 1),
            color, 0, new Vector2(.5f), new Vector2(w, h), SpriteEffects.None, 0) { shader = dye });
    }

    // Подвес маятника. Кинжалы Ока и Короны проходят в двух слоях в RelicEyes.
    private void Charms(List<DrawData> q, Vector2 center, SpriteEffects flip, int tick)
    {
        if (VisibleForm is "Eclipse" or "ClockFlight") return;
        bool clock = Shows(Relic.TemplePendulum);
        // Во время расплаты груз уже движется на длинной цепочке за героем.
        if (clock && !Player.GetModPlayer<PendulumPlayer>().Empowered)
        {
            float t = MathF.Sin(tick * .084f);
            Vector2 hub = center + new Vector2(t * 15, Player.gravDir * (15 - t * t * 5));
            Pair(q, Folder(Relic.SilentClapper) + "/Parts/Bell", 64, 64, tick / 3,
                hub, flip, Dyes[9], .9f, -t, .52f);
            Pair(q, Folder(Relic.MourningVeil) + "/Parts/VeilNeedle", 64, 64, tick / 2,
                hub - new Vector2(t * 22, 0), flip, Dyes[9], .92f, t, .55f);
        }
    }

    // Капли от крыльев и центр тройного сочетания.
    private void Details(List<DrawData> q, Vector2 center, int tick, bool all)
    {
        float up = -Player.gravDir;
        if (Shows(Relic.ProcessionWings) && WingPose == "Flight" && WingFrame % 32 >= 16)
        {
            int age = WingFrame % 32 - 16;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector2 delta = new(sign * (69 + age / 2), -up * (18 + age * 2));
                Pixel(q, center + delta, 2, 4, (Shows(Relic.TemplePendulum) ? Color.Gold : Color.Aquamarine)
                    * (1f - age / 16f), Dyes[11]);
            }
        }
        // Три реликвии образуют чёрный разлом с белым ядром. Никаких изменений характеристик.
        if (all)
        {
            Pixel(q, center, 6, 10, new Color(14, 11, 26));
            Pixel(q, center, 2, tick / 15 % 2 == 0 ? 6 : 4, Color.White);
        }
    }
}

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;
using static gegwdwdw.SlimeArms.SlimeMotion;
using static gegwdwdw.SlimeArms.SlimeTuning;

namespace gegwdwdw.SlimeArms;

// Все точки до вызова Line/Sprite заданы в мире. Не переключаем SpriteBatch игры.
// Изменение цветов или числа сегментов здесь не влияет на столкновения.
internal static class SlimeArt
{
    // Низкая альфа при ярком RGB даёт свечение в стандартном режиме Terraria.
    private static readonly Color Ink = new(3, 10, 20, 230);
    private static readonly Color Sea = new(4, 108, 103, 120);
    private static readonly Color Mint = new(59, 243, 181, 75);
    private static readonly Color Pearl = new(185, 255, 227, 108);

    private static void Line(Vector2 a, Vector2 b, float width, Color tint)
    {
        Vector2 v = b - a;
        if (width <= .05f || v.LengthSquared() <= .001f) return;
        Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value, a - Main.screenPosition,
            new Rectangle(0, 0, 1, 1), tint, v.ToRotation(), new Vector2(0f, .5f),
            new Vector2(v.Length() + .6f, width), SpriteEffects.None, 0f);
    }

    // Вертикальное отражение относительно локальной оси клинка сохраняет хват слева.
    private static void Sprite(Texture2D tex, Vector2 pos, Vector2 pivot, float angle,
        int side, float scale, Color color)
    {
        if (side < 0) pivot.Y = tex.Height - pivot.Y;
        Main.EntitySpriteDraw(tex, pos - Main.screenPosition, null, color, angle, pivot,
            scale, side < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None, 0f);
    }

    // Небольшой четырёхлучевой блик на острие или краю заклинания.
    private static void Star(Vector2 p, float angle, float radius, float power)
    {
        Vector2 a = angle.ToRotationVector2() * radius;
        Vector2 b = new Vector2(-a.Y, a.X) * .63f;
        Line(p - a, p + a, 1.4f, Mint * power);
        Line(p - b, p + b, 1.2f, Pearl * power);
    }

    // Кольцо с разрывами. Ось x направлена вдоль атаки, y — поперёк.
    private static void Ring(Vector2 p, Vector2 x, float r, float phase, float power)
    {
        Vector2 y = new Vector2(-x.Y, x.X);
        Vector2 last = p;
        for (int i = 0; i <= 24; i++)
        {
            float a = phase + i * PI / 12f;
            Vector2 point = p + x * (.45f * r * Cos(a)) + y * (r * Sin(a));
            if (i % 8 != 0) Line(last, point, 1.25f, Mint * power);
            if (i % 8 == 0 && i < 24) Star(point, a, 2.8f, power);
            last = point;
        }
    }

    // Контур старого положения лезвия. Тень, бирюзовая кромка и светлое ядро
    // получают одну координату, чтобы шлейф не отставал от острия при разворотах.
    private static void Ribbon(Vector2 a, Vector2 b, float width, float energy)
    {
        if (energy <= .015f) return;
        Line(a, b, width, Ink * (.88f * energy));
        Line(a, b, width * .73f, Sea * energy);
        Line(a, b, width * .31f, Mint * energy);
        Line(a, b, 1.15f, Pearl * (.81f * energy));
    }

    // Короткий серп остаётся целиком спереди. Срез наружу идёт по верхней
    // половине овала, обратный срез — по нижней. Обе дорожки сходятся на концах.
    private static void Crosscut(Vector2 center, int move, float t, int side, float power)
    {
        Vector2 last = KnifeTip(center, SweepX(move, t), side, move);
        Vector2 second = last;
        for (int i = 1; i <= 18; i++)
        {
            float f = i / 18f;
            float u = SweepX(move, t - .40f * f);
            Vector2 point = KnifeTip(center, u, side, move);
            float k = (1f - .95f * f) * power;
            Ribbon(last, point, 11f * k, k);
            Vector2 echo = point + new Vector2(0f, (move == 0 ? 1f : -1f) * 7f * Sin(f * PI));
            Line(second, echo, 1.4f, Mint * (.72f * k));
            last = point;
            second = echo;
        }
    }

    // Циферблат рисуется в плоскости экрана. В начале видны четыре отметки,
    // затем появляются остальные деления. При схлопывании окружность распадается.
    private static void Dial(Vector2 focus, float radius, float phase, float power, float burst)
    {
        Vector2 last = focus;
        for (int i = 0; i <= 48; i++)
        {
            float a = phase + i * PI / 24f;
            Vector2 dir = a.ToRotationVector2();
            float r = radius + burst * (i % 8) * 1.2f;
            Vector2 p = focus + dir * r;
            if (i % 8 != 0)
            {
                Line(last, p, 3.2f, Ink * (.74f * power));
                Line(last, p, 1.2f, Mint * (.81f * power));
            }
            if (i < 48 && i % 4 == 0)
            {
                bool major = i % 12 == 0;
                Line(p - dir * (major ? 5f : 2f), p + dir * 1.4f, major ? 1.8f : 1f, Pearl * power);
                if (major) Star(p, a, 3.9f, power);
            }
            last = p;
        }
    }

    // На первых двух взмахах циферблат крутится в разные стороны.
    // На третьем шесть копий меняют наклон и вонзаются в его центр.
    // Копии рисуются напрямую, без снарядов и дополнительных срабатываний фазы.
    private static void Chrono(int move, float t, int side, Vector2 axis, Vector2 center)
    {
        bool finale = move == 7;
        float turn = (move == 6 ? -1f : 1f) * side;
        float show = Ease(.01f, .22f, t) * (1f - Ease(.74f, 1f, t));
        float close = Ease(.42f, .72f, t);
        float burst = Ease(.69f, 1f, t);
        float phase = turn * (1.35f * Ease(.03f, .69f, t) - 1.8f * burst);
        Vector2 focus = center + axis * DialDistance;
        float radius = DialRadius * (finale ? 1.06f : .76f)
            * (.36f + .64f * Ease(.01f, .26f, t) - .22f * close + .76f * burst);
        Dial(focus, radius, phase, show * (finale ? 1f : .68f), burst);

        // Две стрелки идут разным ходом и в момент удара меняют направление.
        float tick = turn * (.22f + 5.9f * Ease(.12f, .69f, t) - 1.7f * burst);
        Vector2 fast = tick.ToRotationVector2();
        float slowAngle = tick * -.47f;
        Vector2 slow = slowAngle.ToRotationVector2();
        Line(focus - fast * 3f, focus + fast * (radius * .82f), 1.5f, Mint * show);
        Line(focus, focus + slow * (radius * .52f), 2f, Pearl * show);

        // Кончики копий проходят по спирали к центру. В финале вокруг часов
        // остаются разлетающиеся осколки, которые гаснут к концу атаки.
        Texture2D copy = TextureAssets.Item[ModContent.ItemType<SpiritRapier>()].Value;
        int count = finale ? EchoCount : 2;
        float opacity = (finale ? .91f : .58f) * show * (1f - Ease(.69f, .86f, t));
        for (int i = 0; i < count; i++)
        {
            float a = axis.ToRotation() + 2f * PI * i / count + phase * 1.28f + turn * .51f;
            Vector2 outside = a.ToRotationVector2();
            float tilt = turn * (.98f * (1f - close) + .08f);
            float swordAngle = a + PI + tilt;
            Vector2 along = swordAngle.ToRotationVector2();
            float size = (finale ? .59f : .42f) * (.81f + .19f * show);
            Vector2 point = focus + outside * ((radius + 4f) * (1f - close));
            Vector2 hilt = point - along * (RapierLength * size);
            if (opacity > .01f)
            {
                Line(hilt, point, 5f, Sea * (.57f * opacity));
                Sprite(copy, hilt, new Vector2(6f, 40f), swordAngle + side * .81f,
                    side, size, Color.White * opacity);
                Line(hilt + along * 7f, point, 1.25f, Mint * (.72f * opacity));
                Star(hilt, a, 3.6f, opacity);
            }
        }

        // Разрыв времени — короткая звезда, расходящиеся лучи и россыпь искр.
        float flash = Ease(.57f, .71f, t) * (1f - Ease(.71f, .97f, t));
        Star(focus, .13f * turn, (finale ? 26f : 11f) * flash, flash);
        if (!finale || flash < .01f) return;
        for (int i = 0; i < 16; i++)
        {
            float a = i * 2.4f + turn * .27f;
            Vector2 dir = a.ToRotationVector2();
            float distance = (12f + burst * 47f) * (.71f + .09f * (i % 5));
            Vector2 p = focus + dir * distance;
            Line(p - dir * (flash * 9f), p, 1.5f, Mint * flash);
            if (i % 3 == 0) Star(p, a, 3.8f, flash);
        }
    }

    // Рапира оставляет двойной росчерк. Шлейф повторяет в том числе
    // разворот на третьем движении, опираясь на формулу реального удара.
    private static void RapierTrail(int move, float t, int side, Vector2 axis, Vector2 center,
        Vector2 tip, float power)
    {
        Vector2 last = tip;
        Vector2 echo = tip;
        for (int i = 1; i <= 22; i++)
        {
            float f = i / 22f;
            float u = t - f * (move == 7 ? .24f : .30f);
            float a = axis.ToRotation() + RapierAngle(move, u, side);
            Vector2 dir = a.ToRotationVector2();
            // Шлейф повторяет увеличение всей дуги с учётом выноса руки.
            float reach = (RapierLength + 10f + 5f * Power(u)) * RapierReachScale;
            Vector2 p = center + dir * reach;
            float k = (1f - .96f * f) * power;
            Ribbon(last, p, (move == 7 ? 14f : 10f) * k, k);
            Vector2 twin = p - dir * (10f * Sin(f * PI));
            Line(echo, twin, 1.5f, Mint * (.72f * k));
            if (i % 6 == 0) Star(twin, a, 3f * k, k);
            last = p;
            echo = twin;
        }
    }

    // Настоящее оружие всегда поверх магических копий.
    internal static void Draw(int move, float t, int side, Vector2 axis, Vector2 center,
        Vector2 hand, Vector2 tip, Color light)
    {
        float amount = Power(t);
        bool knife = move < 2;
        if (knife) Crosscut(center, move, t, side, amount);
        else
        {
            Chrono(move, t, side, axis, center);
            RapierTrail(move, t, side, axis, center, tip, amount);
        }
        int id = knife ? ModContent.ItemType<WindRend>() : ModContent.ItemType<SpiritRapier>();
        Vector2 pivot = knife ? new Vector2(6f, 30f) : new Vector2(6f, 40f);
        float offset = knife ? .86f : .81f;
        Vector2 bladeVector = tip - hand;
        float angle = bladeVector.ToRotation();
        // Рисуем от кисти до того же острия, по которому проверяется урон.
        // Значок в инвентаре и декоративные копии сохраняют исходный размер.
        float size = bladeVector.Length() / (knife ? KnifeLength : RapierLength);
        Color tint = Color.Lerp(light, Color.White, .72f);
        Sprite(TextureAssets.Item[id].Value, hand, pivot, angle + side * offset, side, size, tint);
        Star(tip, angle + t * 3f, 6f * amount, amount);
    }

    // Оболочка расширяется к голове. Светлые переливы бегут по ней, но
    // ни волна, ни блики не меняют радиус после окончания надувания.
    private static void Mantle(Vector2 start, Vector2 end, Vector2 dir, float scale, float age)
    {
        Vector2 across = new Vector2(-dir.Y, dir.X);
        Vector2 last = start, left = start, right = start;
        for (int i = 1; i <= 24; i++)
        {
            float u = i / 24f;
            // Сохраняем тонкую шейку у ладони. Расширяем шлейф только у головы.
            float w = scale * (6f / HeadScale + 6.6f * Ease(.22f, .9f, u) + 1.15f * Sin(PI * u * 2f));
            float drift = Sin(u * 9f - age * .11f) * Sin(PI * u) * 1.25f;
            float flash = .5f + .5f * Cos(11f * u - age * .15f);
            Vector2 p = Vector2.Lerp(start, end, u) + across * drift;
            Vector2 a = p + across * w;
            Vector2 b = p - across * w;
            Line(last, p, w * 2f + 3f, Ink);
            Line(last, p, w * 1.86f, Sea * .9f);
            Line(last, p, w * .95f, Mint * (.10f + .09f * flash));
            Line(left, a, 2.2f, Mint * (.52f + .46f * flash));
            Line(right, b, 2.2f, Mint * (.95f - .4f * flash));
            if (i % 7 == 0) Star(b, u + age * .05f, 2.7f * flash, .87f * flash);
            if (i % 4 == 0)
                Star(p + across * (w * .57f * Sin(19f * u)), age * .04f, 2.9f * flash, .72f * flash);
            last = p;
            left = a;
            right = b;
        }
    }

    // Два кометных следа огибают голову. Они не входят в область урона.
    // У препятствия выключаем внешнюю дугу, оставляя свет внутри оболочки.
    private static void Corona(Vector2 head, Vector2 dir, Vector2 normal, float scale,
        float phase, float power)
    {
        if (power < .02f) return;
        Vector2 center = head + dir * (6f * scale);
        for (int k = 0; k < 2; k++)
        {
            float start = phase * 2f + k * PI + .35f * Sin(phase * 2f);
            Vector2 previous = center;
            for (int i = 0; i <= 16; i++)
            {
                float u = i / 16f;
                float a = start - u * 2.1f;
                float radius = 14.8f + 1.2f * Sin(phase * 3f + u * PI) + u * 1.5f;
                Vector2 p = center + (dir * (16f * Cos(a)) + normal * (radius * Sin(a))) * scale;
                float fade = (1f - u) * power;
                if (i == 0) Star(p, phase + k, 2.2f * scale, power);
                else
                {
                    Line(previous, p, 1.8f * scale * fade, Sea * (.53f * fade));
                    Line(previous, p, .67f * scale * fade, Pearl * fade);
                }
                previous = p;
            }
        }
    }

    internal static void Balloon(Vector2 hand, Vector2 tip, Vector2 dir, int side,
        float scale, float growth, float age, int frame, float flash, bool touching, Color light)
    {
        float angle = dir.ToRotation();
        Vector2 head = tip - dir * (23f * scale);
        if (scale > .08f)
        {
            // Шлейф уходит под полупрозрачные языки пламени.
            if (Vector2.Dot(head - hand, dir) > 1f)
                Mantle(hand, head, dir, scale, age);
            Vector2 normal = new Vector2(-dir.Y, dir.X) * side;
            float phase = 2f * PI * frame / HeadFrames;
            if (!touching) Corona(head, dir, normal, scale, phase, growth * (.85f + .15f * Sin(3f * phase)));

            // Кадр 69 × 41. Две прозрачные строки отделяют соседние кадры.
            // Переводим рисунок в координаты ClotShape, где ширина равна 46.
            Texture2D spirit = TextureAssets.Projectile[ModContent.ProjectileType<HeldClot>()].Value;
            int height = spirit.Height / HeadFrames;
            Rectangle source = new Rectangle(0, frame * height, spirit.Width, height);
            SpriteEffects flip = side < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None;
            Main.EntitySpriteDraw(spirit, head - Main.screenPosition, source, Color.White,
                angle, new Vector2(spirit.Width, height) * .5f, scale * 46f / spirit.Width, flip, 0f);

            // После удара даём короткий луч из ядра в сторону глаз. Координаты
            // ядра следуют за движением звезды на ленте даже при повороте влево.
            if (flash > 0f)
            {
                Vector2 core = head + (dir * (2.17f + .83f * Cos(phase * 2f))
                    + normal * (.9f * Sin(phase * 2f))) * scale;
                Star(core, angle, (12f - 5f * flash) * scale, flash);
                Star(core, angle + PI * .25f, 6f * scale, flash * .7f);
                Line(core, tip - dir * (3f * scale), scale * flash, Mint * (.65f * flash));
            }
        }
        // На передней кромке у преграды оставляем короткий перелив.
        // Светится сама слизь, без вспышек за стеной и дополнительных попаданий.
        if (touching && scale > .18f)
        {
            float pulse = .68f + .24f * Sin(age * .19f);
            Star(tip - dir * (3f * scale), angle, 2.6f * scale, pulse);
        }

        // Для тесного пространства уменьшаем только кольцо и талисман у кисти.
        Texture2D orb = TextureAssets.Item[ModContent.ItemType<DevouringClot>()].Value;
        Color tint = Color.Lerp(light, Color.White, .72f);
        float room = MathHelper.Clamp(Vector2.Dot(tip - hand, dir) / 30f, .29f, 1f);
        Sprite(orb, hand, new Vector2(16f, 14f), 0f, 1, .63f * room, tint);
        Ring(hand, dir, (9f + 4f * growth) * room, age * .055f, growth * .75f);
    }

    // Частицы только на графическом клиенте. Они не создают попаданий.
    internal static void Sparks(Vector2 p, Vector2 dir, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 velocity = dir.RotatedByRandom(1.7f) * Main.rand.NextFloat(1f, 3.6f);
            Dust spark = Dust.NewDustPerfect(p, DustID.TintableDustLighted, velocity, 30,
                new Color(100, 255, 194), .95f);
            spark.noGravity = true;
        }
    }
}

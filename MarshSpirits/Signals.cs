using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace gegwdwdw.MarshSpirits;

// Здесь только отрисовка. За момент выстрела отвечают классы врагов.
// Урон и размеры зон попадания ищи в MarshStrike.cs и SpiritMob.cs.

// Все предупреждения берём из собственного атласа MarshStrike.
// Для колец, ряби, следов и штрихов размер на экране равен размеру кадра.
// Масштаба по длине вектора нет, даже если изменены ресурсы самой Terraria.
internal static class Signals
{
    internal static readonly Color Mint = new(121, 255, 214), Gold = new(255, 196, 85),
        Violet = new(207, 163, 255), Red = new(255, 87, 111);

    internal static Texture2D Atlas =>
        TextureAssets.Projectile[ModContent.ProjectileType<MarshStrike>()].Value;

    // Нижние ряды собственного атласа. У каждого эффекта есть прозрачные
    // поля, чтобы фильтр масштабирования не подмешивал соседний кадр.
    // row — верхняя граница полосы в пикселях, frame — номер кадра с нуля.
    // pivot — точка привязки внутри кадра. При перерисовке PNG проверь также размеры прямоугольника.
    private static void Frame(SpriteBatch b, Vector2 at, int row, int frame, int width, int height,
        Vector2 pivot, float opacity, float angle = 0, bool flip = false)
    {
        if (opacity <= 0f || !float.IsFinite(at.X + at.Y + angle))
            return;
        Rectangle source = new Rectangle(frame * width, row, width, height);
        b.Draw(Atlas, at.Floor(), source, Color.White * Math.Min(opacity, 1f), angle, pivot,
            1f, flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
    }
    // Звонарь. Ripple движется с волной, Chime остаётся в точке удара.
    internal static void Ripple(SpriteBatch b, Vector2 at, int age, bool left) =>
        Frame(b, at, 880, (age / 2) % 12, 56, 36, new Vector2(left ? 18 : 38, 23),
            Math.Clamp((39 - age) / 6f, .52f, 1f), 0, left);
    internal static void Chime(SpriteBatch b, Vector2 at, int age) =>
        Frame(b, at, 916, Math.Clamp(age / 2, 0, 7), 100, 54, new Vector2(50, 48), 1f);
    // warm выбирает золотой блик колокола или голубой блик кристалла.
    internal static void Glint(SpriteBatch b, Vector2 at, int age, bool warm, float alpha) =>
        Frame(b, at, warm ? 970 : 1010, (age / 2) % 12, 40, 40, new Vector2(20), alpha);
    internal static void Ember(SpriteBatch b, Vector2 at, int age, float opacity) =>
        Frame(b, at, 1050, (age / 2) % 8, 12, 12, new Vector2(6), opacity);
    // Короткая вспышка при прерывании атаки и отделении игл от крыльев.
    internal static void Shimmer(SpriteBatch b, Vector2 at, int age, bool warm) =>
        Frame(b, at, warm ? 1062 : 1126, Math.Clamp(age, 0, 11), 64, 64, new Vector2(32), 1);
    // Стеклокрыл. Шесть отдельных фрагментов шлейфа вдоль уже пройденной части дуги.
    internal static void Frost(SpriteBatch b, Vector2 at, float angle, float opacity, int i) =>
        Frame(b, at, 1190, i, 20, 24, new Vector2(10, 12), opacity, angle);

    // Не тянем изображение. Берём фрагменты до 24×24 пикселей из белого квадрата.
    // Это же ограничивает размер одного элемента следа после сетевого скачка.
    private static void Stamp(SpriteBatch batch, Texture2D texture, int x, int y, int w, int h, Color color)
    {
        if (w < 1 || h < 1 || w > 24 || h > 24)
            return;
        batch.Draw(texture, new Vector2(x, y), new Rectangle(32, 2, w, h), color);
    }

    // Обе точки уже в экранных пикселях. Пропускаем слишком длинный отрезок при скачке координат.
    internal static void Line(SpriteBatch b, Vector2 a, Vector2 z, Color c, int thickness = 2)
    {
        Vector2 delta = z - a;
        float lenSq = delta.LengthSquared();
        if (!float.IsFinite(lenSq) || lenSq > 160 * 160 || thickness < 1 || thickness > 24 || c.A == 0)
            return;
        int x = (int)MathF.Round(a.X), y = (int)MathF.Round(a.Y);
        int dx = (int)MathF.Round(z.X) - x, dy = (int)MathF.Round(z.Y) - y;
        int half = thickness / 2;
        Texture2D tex = Atlas;
        if (dx == 0 || dy == 0)
        {
            // След на земле, верёвка и бирки. Полосы разбиты на короткие кусочки.
            int startX = x + Math.Min(dx, 0), startY = y + Math.Min(dy, 0);
            int length = Math.Max(1, Math.Abs(dx) + Math.Abs(dy));
            for (int i = 0; i < length; i += 24)
            {
                int n = Math.Min(24, length - i);
                if (dx == 0)
                    Stamp(b, tex, x - half, startY + i, thickness, n, c);
                else
                    Stamp(b, tex, startX + i, y - half, n, thickness, c);
            }
            return;
        }

        // Наклонный штрих растеризуется короткими строками без поворота спрайта.
        // Соседние строки не перекрываются, поэтому полупрозрачный след не мерцает.
        bool horizontal = Math.Abs(dx) >= Math.Abs(dy);
        int steps = Math.Max(Math.Abs(dx), Math.Abs(dy));
        for (int i = 0; i <= steps; i++)
        {
            int px = x + (int)MathF.Round(dx * (i / (float)steps));
            int py = y + (int)MathF.Round(dy * (i / (float)steps));
            if (horizontal)
                Stamp(b, tex, px, py - half, 1, thickness, c);
            else
                Stamp(b, tex, px - half, py, thickness, 1, c);
        }
    }

    // Круг или эллипс целиком помещается в одном готовом кадре.
    // Радиус ограничен зоной самой большой атаки — тремя тайлами.
    internal static void Ring(SpriteBatch b, Vector2 at, float rx, float ry, Color c)
    {
        if (rx < 1 || ry < 1 || rx > 48 || ry > 48 || !float.IsFinite(rx + ry))
            return;
        int n = (int)MathF.Round(rx) - 1;
        int x = n % 10 * 100;
        int row = n / 10;
        bool circle = MathF.Abs(rx - ry) < .5f;
        int h = circle ? 100 : 16;
        int y = circle ? 32 + row * 100
            : 532 + (Math.Clamp((int)MathF.Round(ry), 3, 5) - 3) * 80 + row * 16;
        Vector2 origin = new Vector2(50, h / 2);
        b.Draw(Atlas, new Vector2(MathF.Floor(at.X), MathF.Floor(at.Y)) - origin, new Rectangle(x, y, 100, h), c);
    }

    // Восемь кадров разреза тени лежат в одной горизонтальной полосе на высоте 774 пикселя.
    internal static void Cut(SpriteBatch b, Vector2 center, int age, Color color)
    {
        var frame = new Rectangle(100 * Math.Clamp(age - 1, 0, 7), 774, 100, 100);
        b.Draw(Atlas, new Vector2(MathF.Floor(center.X) - 50, MathF.Floor(center.Y) - 50), frame, color);
    }

    internal static void Spark(SpriteBatch b, Vector2 p, Color c, int r = 4)
    {
        p = new Vector2(MathF.Floor(p.X), MathF.Floor(p.Y));
        Line(b, p - new Vector2(r, 0), p + new Vector2(r, 0), c);
        Line(b, p - new Vector2(0, r + 1), p + new Vector2(0, r + 1), c);
    }

    // Короткое подтверждение прерывания работает и у подключённых игроков.
    // Длина каждого луча не превышает 7 пикселей. Весь эффект гаснет за 12 тиков.
    internal static void BreakFlash(SpriteBatch b, Vector2 center, Color color, int age)
    {
        if (age < 0 || age >= 12)
            return;
        float t = age / 12f;
        for (int j = 0; j < 8; j++)
        {
            Vector2 dir = (j * MathHelper.PiOver4 + .19f).ToRotationVector2();
            Vector2 p = center + dir * (3 + 15 * t);
            Line(b, p, p + dir * (7 - t * 5), Color.Lerp(Color.White, color, t) * (1 - t));
        }
    }
}

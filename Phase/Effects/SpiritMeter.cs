using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static System.MathF;

namespace gegwdwdw;

// Визуальный таймер. Не меняет способность, откат, характеристики и сетевые пакеты.
internal sealed class MeterPulse
{
    private bool initialized, wasActive, wasReady;
    internal int Time { get; private set; }
    internal int Age { get; private set; } = 100;
    internal bool Activation { get; private set; }
    internal int Lifetime => Activation ? 38 : 54;

    internal void Reset()
    {
        initialized = wasActive = wasReady = Activation = false;
        Age = 100;
        Time = 0;
    }

    internal void Tick(bool active, bool ready)
    {
        Time = (Time + 1) % 3600;
        if (Age < 100) Age++;
        // Первый кадр при входе в мир не считается завершением восстановления.
        bool started = active && !wasActive;
        bool charged = initialized && !wasActive && !wasReady && ready;
        if (started || charged)
        {
            Activation = started;
            Age = 0;
        }
        // Короткое действие или снятие сета может прервать вспышку активации.
        if (!active && wasActive) Age = 100;
        initialized = true;
        wasActive = active;
        wasReady = ready;
    }
}

internal sealed class SpiritMeter : IDisposable
{
    // Размеры в единицах интерфейса. Отступ 334 при масштабе скриншота даёт X ≈ 1562.
    internal const int Height = 96;
    private const int Right = 334, Top = 33, W = 16;
    private const int FrameW = 56, FrameH = Height + 44;
    private readonly Texture2D frame, liquid, halo, pixel;

    internal static Point Position(int screenWidth, float mapScale)
    {
        // Левая граница мини-карты в Terraria — 52 + 240 × масштаб от правого края.
        int map = 52 + (int)Ceiling(240 * Math.Clamp(mapScale, 1f, 4f));
        int gap = Math.Max(Right, map + 42);
        int x = Math.Max(150, screenWidth - gap);
        // Для узких экранов уводим подпись ниже панели быстрого доступа.
        return new Point(x, x < 640 ? Top + 85 : Top);
    }

    internal static int FilledPixels(bool active, int remaining, int duration, int cd, int total)
    {
        float part = active ? remaining / (float)Math.Max(1, duration) : 1f - cd / (float)Math.Max(1, total);
        return (int)Math.Round(Height * Math.Clamp(part, 0f, 1f));
    }

    // Текстуры создаются один раз на клиенте. Во время игры загрузка файлов не требуется.
    internal SpiritMeter(GraphicsDevice device)
    {
        pixel = Texture(device, 1, 1, new[] { Color.White });
        frame = Texture(device, FrameW, FrameH, MakeFrame());
        liquid = Texture(device, W, Height, MakeGradient());
        var glow = new Color[48 * 48];
        for (int j = 0; j < glow.Length; j++)
        {
            float x = (j % 48 - 23.5f) / 24f, y = (j / 48 - 23.5f) / 24f;
            glow[j] = Color.White * Pow(Max(0f, 1f - x * x - y * y), 3f);
        }
        halo = Texture(device, 48, 48, glow);
    }

    private static Texture2D Texture(GraphicsDevice device, int w, int h, Color[] colors)
    {
        var tex = new Texture2D(device, w, h);
        tex.SetData(colors);
        return tex;
    }

    public void Dispose()
    {
        frame.Dispose();
        liquid.Dispose();
        halo.Dispose();
        pixel.Dispose();
    }

    // Рельефная оправа в два пикселя. Строки задают правую половину, левая зеркальная.
    private static Color[] MakeFrame()
    {
        Color[] art = new Color[FrameW * FrameH];
        static Color Ink(char c) => c switch
        {
            'k' => new Color(19, 13, 37),  'n' => new Color(48, 37, 72),
            's' => new Color(105, 61, 58), 'b' => new Color(174, 103, 53),
            'g' => new Color(240, 171, 71),'h' => new Color(255, 230, 137),
            'w' => new Color(255, 253, 213),'i' => new Color(48, 55, 119),
            'a' => new Color(52, 127, 218),'t' => new Color(36, 228, 233),
            'l' => new Color(191, 255, 247), _ => Color.Transparent
        };
        // Координаты отсчитываются от центральной оси и верхней границы заполнения.
        void Row(int y, string pattern)
        {
            for (int col = 0; col < pattern.Length; col++)
            {
                if (pattern[col] == '.') continue;
                Color ink = Ink(pattern[col]);
                for (int j = 0; j < 2; j++)
                for (int i = 0; i < 2; i++)
                {
                    int offset = (y + 22 + j) * FrameW, dx = col * 2 + i;
                    art[offset + FrameW / 2 + dx] = art[offset + FrameW / 2 - dx - 1] = ink;
                }
            }
        }

        // Камерные отблески на двух золотых направляющих.
        for (int y = 0; y < Height; y += 2)
        {
            int d = y % 24;
            Row(y, d < 4 ? "....khbk" : d < 10 ? "....kgsk" : "....kbsk");
        }
        for (int y = 24; y < Height; y += 24)
        {
            Row(y - 4, "....kggk");
            Row(y - 2, "...kwhggk");
            Row(y,     "...kbgsk");
            Row(y + 2, "....ksbk");
        }
        // Крылатый венец с двухцветным кристаллом и чеканная нижняя подвеска.
        string[] crown = {
            "k.........kk", "hk.......kgk", "ghk.....khgk", "kghkk..khgsk",
            "lkgbkkkhgbk", "tlkhgghgbkk", "ttkbgbsnkhgk", "aikhnkkhgsk",
            "ikghgghgsk", "khgbsbbsk", "ggbkknksk", "bsk.khbk", "kk..kggk"
        };
        for (int j = 0; j < crown.Length; j++) Row(-22 + 2*j, crown[j]);
        string[] foot = {
            "...kkhgsk", "..kghgbsk", ".kkshgsgk", "kggkkbkk",
            "hkbggsk", "tkhgbk", "akgsk", "khbk", "gbk", "sk", "k"
        };
        for (int j = 0; j < foot.Length; j++) Row(Height - 4 + 2*j, foot[j]);
        return art;
    }

    // Стекло с градиентом от мятного света к индиго и фиолетовому основанию.
    private static Color[] MakeGradient()
    {
        var colors = new Color[W * Height];
        Color[] stops = { new(156, 255, 232), new(30, 230, 239), new(46, 147, 254),
            new(106, 73, 255), new(190, 81, 248) };
        for (int y = 0; y < Height; y++)
        {
            float f = y * 4f / Height;
            Color c = Color.Lerp(stops[(int)f], stops[(int)f + 1], f - (int)f);
            for (int x = 0; x < W; x++)
            {
                Color shade = x < 2 || x >= W - 2 ? Color.Lerp(c, new Color(24, 19, 87), .48f) :
                    x < 4 ? Color.Lerp(c, Color.White, .48f) :
                    x >= W - 5 ? Color.Lerp(c, new Color(51, 35, 162), .25f) : c;
                colors[y * W + x] = shade;
            }
        }
        return colors;
    }

    private void Box(SpriteBatch b, int x, int y, int w, int h, Color color)
    {
        if (w > 0 && h > 0) b.Draw(pixel, new Rectangle(x, y, w, h), color);
    }

    // В обычном режиме AlphaBlend нулевая альфа с цветным RGB даёт мягкий свет.
    private void Light(SpriteBatch b, int x, int y, int rx, int ry, Color c, float power)
    {
        c.A = 0;
        b.Draw(halo, new Rectangle(x - rx, y - ry, rx * 2, ry * 2), c * power);
    }

    private void Star(SpriteBatch b, int x, int y, int r, Color c, float power)
    {
        if (r <= 0 || power <= 0f) return;
        Light(b, x, y, r * 2 + 5, r * 2 + 5, c, power * .78f);
        Box(b, x - r, y - 1, r * 2, 2, c * power);
        Box(b, x - 1, y - r - 1, 2, 2 * r + 2, c * power);
        Box(b, x - 2, y - 2, 4, 4, Color.White * power);
    }

    internal void Paint(SpriteBatch b, int x, int top, int fill, bool active, bool ready, MeterPulse fx)
    {
        int bottom = top + Height, surface = bottom - fill;
        int left = x - W / 2;
        float time = fx.Time * PI / 60f;
        Color teal = new(65, 252, 244), violet = new(177, 115, 255), gold = new(255, 208, 98);
        float beat = .5f + .5f * Sin(time);
        // Подсветка артефакта при готовности и во время действия.
        if (ready || active)
            Light(b, x, top + Height / 2, 38, 94, active ? violet : teal, .21f + .10f * beat);

        Box(b, left, top, W, Height, new Color(22, 16, 51));
        Box(b, left + 2, top, W - 4, Height, new Color(39, 39, 80));
        if (fill > 0)
        {
            // Отсекаем верх градиента без растягивания. Его снизу вверх открывает таймер.
            b.Draw(liquid, new Rectangle(left, surface, W, fill), new Rectangle(0, Height - fill, W, fill), Color.White);
            for (int i = 0; i < 5; i++)
            {
                int yy = bottom - 2 - (fx.Time * (1 + i % 2) / 2 + i * 19) % Height;
                if (yy < surface) continue;
                int xx = x + (int)(4 * Sin(time + i * 2.4f));
                Box(b, xx, yy, 2, 2, Color.White * (.52f + .28f * Sin(time + i)));
            }
            Box(b, left, surface, W, Math.Min(fill, 2), Color.White * .9f);
            if (fill < Height) Light(b, x, surface, 14, 8, teal, .54f);
        }

        b.Draw(frame, new Vector2(x - FrameW / 2, top - 22), Color.White);
        Light(b, x, top - 11, 12, 12, teal, .24f + beat * .32f);
        if (ready) Star(b, x, top - 12, 2 + (int)(3 * beat), teal, .54f + .37f * beat);
        if (active)
        {
            // Две блуждающие искры движутся вдоль граней, пока способность действует.
            for (int i = -1; i <= 1; i += 2)
                Star(b, x + 16 * i, top + Height / 2 + (int)(i * 43 * Sin(time * 2)), 3, gold, .86f);
        }
        if (fx.Age < fx.Lifetime)
            Flash(b, x, top, fx.Age / (float)fx.Lifetime, fx.Activation, teal, violet, gold);
    }

    private void Flash(SpriteBatch b, int x, int top, float t, bool activation, Color teal, Color violet, Color gold)
    {
        // При активации энергия стекает от верхнего кристалла к основанию.
        // Когда заряд восстановлен, золотой блик поднимается вверх и зажигает венец.
        float p = Math.Clamp(t * 1.65f, 0f, 1f);
        int y = top + (int)Round((activation ? p : 1f - p) * Height);
        Color color = activation ? teal : gold;
        float light = 1f - t * t;
        if (p < 1f)
        {
            Light(b, x, y, 34, 20, color, .86f * light);
            Box(b, x - W / 2, y - 1, W, 3, Color.White * light);
            for (int side = -1; side <= 1; side += 2)
            {
                int rail = x + side * (17 + (int)(6 * Sin(PI * p)));
                Star(b, rail, y, 5, color, light);
            }
        }

        // Пиксельный салют. Движение вычисляется по времени, без генерации частиц мира.
        for (int i = 0; i < 16; i++)
        {
            float a = (t - (i % 4) * .056f) / .81f;
            if (a <= 0f || a >= 1f) continue;
            int side = i % 2 == 0 ? 1 : -1;
            float drift = 1f - (1f - a) * (1f - a);
            int dx = (int)(14 + (13 + i * 7 % 14) * drift);
            int dy = (i * 37) % 91;
            int py = top + dy + (int)((activation ? 19 : -24) * drift);
            float brightness = Sin(PI * a);
            Star(b, x + side * dx, py, i % 3 == 0 ? 4 : 2, i % 3 == 0 ? Color.White :
                activation ? violet : gold, brightness);
        }

        float flare = activation ? Max(0, 1f - t * 1.85f) : Max(0, 1f - Abs(t - .61f) * 2.65f);
        if (flare > 0f)
        {
            Light(b, x, top - 11, 30, 26, color, flare);
            Star(b, x, top - 11, 4 + (int)(11 * flare), color, flare);
        }
    }
}

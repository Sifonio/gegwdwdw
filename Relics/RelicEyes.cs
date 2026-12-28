using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using static gegwdwdw.RelicBalance;

namespace gegwdwdw;

public sealed partial class RelicPlayer
{
    // У кожи храним границы радужки, у головного убора — только прозрачность и яркость.
    // Слабые ключи не удерживают старые текстуры шлемов при смене набора ресурсов.
    private static readonly Dictionary<(Texture2D, int), Rectangle[]> irises = new();
    private static readonly ConditionalWeakTable<Texture2D, byte[]> visors = new();
    internal static void ClearEyeCache()
    {
        irises.Clear();
        visors.Clear();
    }

    private static Texture2D SkinTexture(int skin, int layer)
    {
        var textures = TextureAssets.Players;
        return textures != null && (uint)skin < textures.GetLength(0) && layer < textures.GetLength(1)
            && textures[skin, layer] is { IsLoaded: true } asset ? asset.Value : null;
    }

    // Смотрим только уже загруженные слои. Полная маска может рисоваться как AccFace.
    private Texture2D HelmetTexture()
    {
        if (Player.head > 0 && Player.head < TextureAssets.ArmorHead.Length
            && TextureAssets.ArmorHead[Player.head] is { IsLoaded: true } helmet)
            return helmet.Value;
        int face = Player.faceHead > 0 ? Player.faceHead : Player.face;
        return FaceReplacesHead && face > 0 && face < TextureAssets.AccFace.Length
            && TextureAssets.AccFace[face] is { IsLoaded: true } mask ? mask.Value : null;
    }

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

    // Читаем небольшую ленту один раз. Не трогаем сжатые форматы и огромные атласы
    // сторонних модов. Для них достаточно геометрии реальной команды рисования.
    private static Color[] ReadHeadPixels(Texture2D tex)
    {
        if (tex.IsDisposed || tex is RenderTarget2D || tex.Format != SurfaceFormat.Color || tex.Width > 128
            || tex.Height > 4096 || tex.Width * tex.Height > 131072) return Array.Empty<Color>();
        try
        {
            var data = new Color[tex.Width * tex.Height];
            tex.GetData(data);
            return data;
        }
        catch (Exception ex) when (ex is NotSupportedException or InvalidOperationException or ArgumentException)
        {
            return Array.Empty<Color>();
        }
    }

    private static Rectangle[] IrisFrames(Texture2D tex, int height)
    {
        if (irises.TryGetValue((tex, height), out var saved)) return saved;
        var result = Array.Empty<Rectangle>();
        Color[] data = ReadHeadPixels(tex);
        if (data.Length > 0 && height > 0)
        {
            result = new Rectangle[tex.Height / height];
            for (int row = 0; row < result.Length; row++)
                result[row] = IrisBounds(data, tex.Width, height, row);
        }
        irises[(tex, height)] = result;
        return result;
    }

    // Ноль обозначает отверстие, значения 1–255 — яркость непрозрачной ткани или металла.
    private static byte[] ReadVisor(Texture2D texture)
    {
        Color[] data = ReadHeadPixels(texture);
        var result = new byte[data.Length];
        for (int i = 0; i < data.Length; i++)
        {
            Color c = data[i];
            if (c.A >= 128) result[i] = (byte)Math.Max(1, (c.R * 3 + c.G * 6 + c.B) / 10);
        }
        return result;
    }

    // Находим ближайшую прорезь шириной хотя бы в два пикселя. Искать по всему шлему
    // нельзя — глаз иначе перескакивает на рога, узоры или дальний глаз.
    private static Vector2 FitVisor(Texture2D texture, Rectangle frame, Vector2 local, ref int height)
    {
        int x = (int)MathF.Round(local.X), y = (int)MathF.Round(local.Y);
        if (x < 5 || x > frame.Width - 5 || y < 6 || y > frame.Height - 6
            || frame.X < 0 || frame.Y < 0 || frame.Right > texture.Width || frame.Bottom > texture.Height)
            return local;
        byte[] map = visors.GetValue(texture, ReadVisor);
        if (map.Length == 0) return local;

        // Берём более светлый из двух соседних пикселей. Строка прозрачна, только
        // когда открыты оба пикселя. Все координаты считаем внутри текущего кадра.
        int Line(int cx, int cy)
        {
            int i = (frame.Y + cy) * texture.Width + frame.X + cx;
            return Math.Max(map[i - 1], map[i]);
        }
        if (Line(x, y - 1) == 0 && Line(x, y) == 0)
        {
            // Лицо открыто. Сохраняем точное положение глаза и обрезаем только высоту
            // градиента, если прорезь уже радужки.
            if (Line(x, y - 2) != 0 || Line(x, y + 1) != 0) height = 2;
            return local;
        }

        // Для закрытого забрала достаточно точки 2×2. При отсутствии явной щели
        // остаёмся на анатомической позиции глаза, даже если игра спрятала слой лица.
        height = 2;
        Vector2 best = local;
        int score = int.MaxValue;
        for (int dx = -2; dx <= 2; dx++)
        for (int dy = -3; dy <= 3; dy++)
        {
            int cx = x + dx, cy = y + dy;
            int level = Math.Max(Line(cx, cy - 1), Line(cx, cy));
            int distance = dx * dx + dy * dy;
            // Смотрим кромки на расстоянии одного-двух пикселей от проверяемой пары.
            // Это позволяет распознать и узкую щель, и более широкое забрало.
            int above = Math.Max(Line(cx, cy - 2), Line(cx, cy - 3));
            int below = Math.Max(Line(cx, cy + 1), Line(cx, cy + 2));
            if (level == 0)
            {
                // За пределами радужки нужна кромка с двух сторон, иначе это край шлема.
                if (distance > 4 && (above == 0 || below == 0)) continue;
            }
            else
            {
                // У глухого шлема прорезь бывает нарисована. Принимаем только тёмную
                // горизонтальную полоску со светлыми кромками сверху и снизу.
                if (level > 85 || Math.Min(above, below) < level + 30) continue;
                int left = Math.Max(Line(cx - 2, cy - 1), Line(cx - 2, cy));
                int right = Math.Max(Line(cx + 2, cy - 1), Line(cx + 2, cy));
                if (!(left > 0 && left <= level + 20) && !(right > 0 && right <= level + 20)) continue;
                distance += 14; // настоящая прозрачная прорезь имеет приоритет
            }
            if (distance >= score) continue;
            score = distance;
            best = new Vector2(cx, cy);
        }
        return best;
    }

    // Обратное преобразование к OnSprite. Переводим глаз с лица на ленту шлема,
    // даже если у шляпы свой отступ, точка вращения или масштаб.
    private static Vector2 ToLocal(DrawData part, Rectangle frame, Vector2 point)
    {
        Vector2 local = (point - part.position).RotatedBy(-part.rotation) / part.scale + part.origin;
        if ((part.effect & SpriteEffects.FlipHorizontally) != 0) local.X = frame.Width - local.X;
        if ((part.effect & SpriteEffects.FlipVertically) != 0) local.Y = frame.Height - local.Y;
        return local;
    }

    // Одна привязка для зрачка, линзы и начала шлейфа. Историю движения используем
    // только для хвоста шлейфа. Копии игрока до bodyStart не участвуют в поиске глаза.
    private bool LocateEye(in PlayerDrawSet d, out Vector2 eye, out int height, out float rotation)
    {
        var q = d.DrawDataCache;
        int row = FrameRow(Player.bodyFrame);
        int lift = Raised(row) ? 2 : 0;
        bool covered = FindSprite(q, HelmetTexture(), out var hat, out var src, bodyStart)
            && hat.scale.X > 0 && hat.scale.Y > 0;
        Texture2D eyes = SkinTexture(d.skinVar, 2);
        bool skin = FindSprite(q, eyes, out var face, out var rect, bodyStart);
        height = 2;

        // У Эха оба глаза нарисованы на ткани. Берём ближний из них. Terraria обрезает
        // кадры шлемов до 52 или 48 пикселей, поэтому шаг берём из bodyFrame (56).
        if (covered && EchoHelmet)
        {
            Vector2 onHood = new(23, 21 - lift + Player.bodyFrame.Y - src.Y);
            eye = OnSprite(hat, src, onHood);
            rotation = hat.rotation;
            return true;
        }

        // Если лицо отключено, повторяем геометрию штатного кадра глаз, не включая
        // сам слой кожи. В частности, не выдаём центр туловища за ось поворота головы.
        if (!skin)
        {
            rect = Player.bodyFrame;
            face = new DrawData
            {
                position = HeadPivot(d), origin = d.headVect, scale = Vector2.One,
                effect = d.playerEffect, rotation = Player.headRotation
            };
        }
        // Даже под глухим шлемом учитываем форму радужки из активного набора текстур.
        // (23,20) — запасная точка только для случая, когда лента недоступна.
        Vector2 local = new(23, 20 - lift);
        if (eyes != null && rect.Width == eyes.Width && rect.Height > 0)
        {
            var frames = IrisFrames(eyes, rect.Height);
            int index = FrameRow(rect);
            if ((uint)index < frames.Length && !frames[index].IsEmpty)
            {
                Rectangle iris = frames[index];
                local = new Vector2(iris.X - rect.X + iris.Width * .5f, iris.Y + iris.Height * .5f);
                height = skin && iris.Height >= 4 ? 4 : 2;
            }
            else if ((uint)index < frames.Length && !covered)
                skin = false; // Пустой кадр лица без шлема — не рисуем зрачок на закрытом веке.
        }
        eye = OnSprite(face, rect, local);
        rotation = face.rotation;
        if (covered && Player.head != LostShroud.OpenHood)
        {
            // Шлем, который полностью заменяет голову, может иметь собственный поворот
            // или масштаб. На обычной ленте сохраняем его привязку, включая обрезку
            // высоких шляп. Для отдельной шляпы поверх лица точку задаёт само лицо.
            bool replacesFace = !skin && d.helmetOffset == Vector2.Zero && src.Width == rect.Width
                && src.Height <= rect.Height && rect.Height - src.Height <= 8 && Math.Abs(src.Y - rect.Y) <= 2;
            Vector2 target = replacesFace ? local + new Vector2(0, rect.Y - src.Y) : ToLocal(hat, src, eye);
            Vector2 fitted = FitVisor(hat.texture, src, target, ref height);
            if (replacesFace || fitted != target)
            {
                eye = OnSprite(hat, src, fitted);
                rotation = hat.rotation;
            }
        }
        return skin || covered || (!Player.invis && (Player.head > 0 || FaceReplacesHead));
    }

    // Настройки следа Ока и Короны. Длины в пикселях при обычном масштабе.
    // Первый размер — в покое, второй — прибавка при разгоне до 7 пикселей за тик.
    private const float MothLength = 38f, MothStretch = 34f;
    private const float CrownLength = 46f, CrownStretch = 38f;
    private const int TrailFrames = 240; // Четыре секунды по 60 кадров. Все волны замыкаются вместе.
    private const int TrailSteps = 32;   // Отрезки вдоль линии. Больше — плавнее изгиб, дороже отрисовка.
    private const int TrailMemory = 25;  // Текущая позиция и 24 предыдущие (0,4 секунды движения).

    // Память принадлежит конкретному игроку. Храним мировые координаты, чтобы положение
    // камеры не влияло на форму следа. При повторной отрисовке кадра историю не сдвигаем.
    private Vector2[] trailPoints;
    private int trailSize, trailHead, trailFacing;
    private float trailGravity, trailSpeed;

    private void ResetTrail()
    {
        trailSize = trailHead = 0;
        trailSpeed = 0;
    }

    // Вызывается один раз за игровой тик из UpdateCloth. При развороте, смене
    // гравитации или телепорте прежняя траектория больше не подходит.
    private void UpdateTrail()
    {
        if (Select(visible, Branch.Glass) is not (Relic.GlassOculus or Relic.AbsentCrown))
        {
            ResetTrail();
            return;
        }

        trailPoints ??= new Vector2[TrailMemory];
        Vector2 now = Player.Center;
        if (trailFacing != Player.direction || trailGravity != Player.gravDir
            || (trailSize > 0 && Vector2.DistanceSquared(now, trailPoints[trailHead]) > 48 * 48))
            ResetTrail();
        trailGravity = Player.gravDir;
        trailFacing = Player.direction;

        // След быстрее вытягивается при рывке, чем сокращается при торможении.
        float target = Math.Min(1f, Player.velocity.Length() / 7f);
        trailSpeed = trailSize == 0 ? target
            : MathHelper.Lerp(trailSpeed, target, target > trailSpeed ? .20f : .105f);

        // Кольцевой буфер не требует копирования всех позиций на каждом шаге.
        trailHead = (trailHead + 1) % TrailMemory;
        trailPoints[trailHead] = now;
        trailSize = Math.Min(trailSize + 1, TrailMemory);
    }

    // u = 0 у зрачка, u = 1 на конце. Между двумя тиками берём промежуточную позицию.
    // Пока история заполняется, не читаем оставшиеся от прошлого перемещения координаты.
    private Vector2 PastOffset(float u)
    {
        if (trailSize < 2) return Vector2.Zero;
        float age = Math.Min((TrailMemory - 1) * u, trailSize - 1);
        int i = Math.Min((int)age, trailSize - 2);
        int a = (trailHead - i + TrailMemory) % TrailMemory;
        int b = (a + TrailMemory - 1) % TrailMemory;
        Vector2 now = trailPoints[trailHead];
        return Vector2.Lerp(trailPoints[a] - now, trailPoints[b] - now, age - i);
    }

    // Соединяем точки сплошной линией. Небольшой нахлёст закрывает стыки при резких
    // изгибах. Округляем только сам глаз, чтобы движущийся хвост не прыгал по сетке.
    private static void TrailLine(List<DrawData> q, Vector2 a, Vector2 b, float width, Color color, int dye)
    {
        Vector2 delta = b - a;
        q.Add(new DrawData(TextureAssets.MagicPixel.Value, (a + b) * .5f, new Rectangle(0, 0, 1, 1),
            color, delta.ToRotation(), new Vector2(.5f), new Vector2(delta.Length() + .65f, width),
            SpriteEffects.None, 0) { shader = dye });
    }

    // Два разных силуэта. У Ока плавная волна с тонкой второй нитью,
    // у Короны более резкие гребни и язычки пламени над основной линией.
    private void EyeFlame(List<DrawData> q, Vector2 eye, int tick, Relic item)
    {
        int dye = Dyes[(int)item];
        bool crown = item == Relic.AbsentCrown;
        Color white = crown ? new Color(255, 249, 208) : new Color(228, 255, 255);
        Color core = crown ? new Color(255, 192, 65) : new Color(61, 239, 255);
        Color rim = crown ? new Color(249, 61, 62) : new Color(94, 122, 255);
        Color shadow = crown ? new Color(143, 32, 71) : new Color(30, 82, 155);
        float length = crown ? CrownLength + CrownStretch * trailSpeed : MothLength + MothStretch * trailSpeed;
        float phase = tick % TrailFrames * (MathHelper.TwoPi / TrailFrames);

        // Временные точки живут только до конца этого вызова, без новых массивов в куче.
        Span<Vector2> line = stackalloc Vector2[TrailSteps + 1];
        line[0] = eye;
        Pixel(q, eye, 2, 2, white, dye);
        Vector2 previousWisp = eye;
        for (int i = 1; i <= TrailSteps; i++)
        {
            float u = i / (float)TrailSteps;
            Vector2 history = PastOffset(u);
            // Инерция сглаживает смену направления в вершине прыжка. Ограничиваем
            // смещение при полёте и падении, чтобы след не перекрывал всё тело.
            float lag = Math.Clamp(-history.X * Player.direction * .055f, -6f * u, 6f * u);
            float rise = Math.Clamp(history.Y * Player.gravDir * .30f, -32f * u, 32f * u);
            float wave = MathF.Sin(phase * (crown ? 4 : 3) - u * 8.6f);
            float ripple = MathF.Sin(phase * (crown ? 9 : 7) - u * 16f);
            // У корня оставляем прямой участок. Чем дальше от глаза, тем свободнее
            // движется свет. Стартовая точка по-прежнему определяется в LocateEye.
            float free = MathHelper.SmoothStep(0f, 1f, Math.Min(1f, u * 3f));
            float curl = (crown ? -10f : -7f) + (5f + trailSpeed) * wave + (crown ? 2.4f : 1.5f) * ripple;
            line[i] = eye + Offset(-length * u - lag, free * (rise + u * curl));

            // Широкое свечение можно рисовать сразу на два отрезка. Так оно меньше
            // засвечивает лицо. Нулевая альфа даёт сложение цветов с фоном.
            float fade = 1f - u * u * u;
            if ((i & 1) == 0)
            {
                Color edge = Color.Lerp(core, rim, u);
                Color glow = new Color(edge.R, edge.G, edge.B, (byte)0);
                TrailLine(q, line[i - 2], line[i], (crown ? 8f : 6f) - 3f * u,
                    glow * ((.18f + .045f * wave) * fade), dye);
            }

            // Одна нить огибает бирюзовую волну. Золотые язычки отрываются только вверх.
            float spread = free * MathF.Sin(MathHelper.Pi * u);
            float split = crown ? -3.2f - 2.6f * ripple : 4.8f * MathF.Sin(phase * 5 - 10.5f * u);
            Vector2 wisp = line[i] + Offset(0, spread * split);
            if (u > .18f)
                TrailLine(q, previousWisp, wisp, crown ? 1.7f : 1.2f,
                    Color.Lerp(rim, core, .45f + .35f * wave) * (.8f * spread), dye);
            previousWisp = wisp;
            // Весь контур кладём под светлую линию, чтобы его края не оставляли
            // тёмных поперечных полосок на стыках соседних отрезков.
            TrailLine(q, line[i - 1], line[i], 3.75f - 1.2f * u, shadow * (.53f * fade), dye);
        }

        // Светлая жила непрерывна. Узкий блик бежит от глаза к кончику шлейфа.
        for (int i = 1; i <= TrailSteps; i++)
        {
            float u = (i - .5f) / TrailSteps;
            float pulse = .5f + .5f * MathF.Cos(phase * 6 - u * 10f);
            pulse *= pulse;
            pulse *= pulse;
            float fade = 1f - u * u * u * u;
            Color tint = Color.Lerp(white, core, Math.Min(1f, u * 3.2f));
            tint = Color.Lerp(tint, rim, u * u);
            tint = Color.Lerp(tint, white, .74f * pulse);
            float width = 2.25f - 1.20f * u + .55f * pulse;
            TrailLine(q, line[i - 1], line[i], width, tint * fade, dye);
        }

        // Искры не создают частиц в мире и не требуют сетевых пакетов. За время жизни
        // каждая проходит вдоль волны и гаснет. Периоды делят цикл из 240 тиков без остатка.
        for (int i = 0; i < (crown ? 4 : 3); i++)
        {
            int period = i switch { 0 => 60, 1 => 48, 2 => 80, _ => 40 };
            float age = (tick + 17 * i) % period / (float)period;
            float along = (.28f + .70f * age) * TrailSteps;
            int k = (int)along;
            Vector2 at = Vector2.Lerp(line[k], line[k + 1], along - k);
            float side = !crown && i == 1 ? 1f : -1f;
            at += Offset(0, side * (1f + age * (crown ? 12f : 8f)));
            float light = MathF.Sin(age * MathHelper.Pi);
            Color spark = Color.Lerp(core, white, light) * light;
            if (crown)
                TrailLine(q, at, at + Offset(-1.6f, -2.6f), 1.4f, spark, dye);
            else
            {
                Pixel(q, at, 2, 2, spark, dye);
                if (light > .84f)
                {
                    float shine = (light - .84f) * 4f;
                    Pixel(q, at, 4, 1, core * shine, dye);
                    Pixel(q, at, 1, 6, white * shine, dye);
                }
            }
        }
    }

    // У младших предметов градиент умещается в самой радужке. У старших только шлейф.
    private void EyesAndLenses(in PlayerDrawSet d, int tick)
    {
        Relic item = Select(visible, Branch.Glass);
        if (item == Relic.None) return;
        var q = d.DrawDataCache;
        bool found = LocateEye(d, out Vector2 eye, out int height, out float rotation);
        // Pixel округляет координаты вниз. Привязываем оба эффекта к одному ближайшему
        // пикселю, чтобы ошибка округления при наклоне головы не сдвигала начало шлейфа.
        eye = new Vector2(MathF.Round(eye.X), MathF.Round(eye.Y));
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
            Vector2 line = eye + Offset(0, y + .5f - height * .5f).RotatedBy(rotation);
            q.Add(new DrawData(TextureAssets.MagicPixel.Value, line, new Rectangle(0,0,1,1),
                tint, rotation, new Vector2(.5f), new Vector2(2,1), SpriteEffects.None, 0) { shader = dye });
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

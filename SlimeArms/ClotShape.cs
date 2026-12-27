using System;
using Microsoft.Xna.Framework;
using Terraria;
using static gegwdwdw.SlimeArms.SlimeTuning;

namespace gegwdwdw.SlimeArms;

// Общая форма для рисунка и столкновений. Все расстояния измеряем в пикселях
// от центра героя вдоль прицела. Длина включает голову, а не только шлейф.
internal static class ClotShape
{
    private const float Step = 3f; // Шаг вдоль луча. Границу уточняем до пикселя.
    private const float Gap = 2.75f; // Небольшой зазор между контуром и блоком.

    // Твёрдую часть склонов и полублоков определяет игра. Сквозные платформы
    // не мешают прицеливаться. За границы мира точечные проверки не выходят.
    private static bool Solid(Vector2 p)
        => !WorldGen.InWorld((int)(p.X / 16f), (int)(p.Y / 16f), 1)
            || Collision.IsWorldPointSolid(p, true);

    // Свободное пространство поперёк атаки. Запас нужен для покачивания.
    private static float Room(Vector2 p, Vector2 normal, float extent)
    {
        for (float r = 2f; r <= extent + 4f; r += 4f)
        {
            if (!Solid(p + normal * r)) continue;
            float edge = r;
            for (int j = 1; j <= 3 && r > j; j++)
            {
                if (!Solid(p + normal * (r - j))) break;
                edge = r - j;
            }
            return MathF.Max(0f, edge - Gap);
        }
        return extent + 5f;
    }

    // Условный размер 46 × 26. Кадр 69 × 39 переводится в него при рисовании.
    // Две прямые у носа дают запас на наклонные поверхности.
    private static float Width(float x, float length, float size)
    {
        float back = length - x;
        float body = MathF.Min(13f, 5f + 16f * x / length) * size;
        return MathF.Min(body, MathF.Min(5f * size + 1.7f * back, 10f * size + .5f * back));
    }

    // Обратная формула к Width. Находим размер целой головы для доступного
    // просвета. На ровной стене прежде всего укорачивается соединяющий шлейф.
    private static float Fit(float x, float length, float room)
    {
        float back = length - x;
        float body = room / MathF.Min(13f, 5f + 16f * x / length);
        return MathF.Max(body, MathF.Max((room - 1.7f * back) / 5f, (room - .5f * back) / 10f));
    }

    // Находим наибольший допустимый масштаб с учётом длины и боковых препятствий.
    private static float Capacity(ReadOnlySpan<float> room, float length, float maxSize)
    {
        if (length <= 2f) return 0f;
        float grip = MathF.Min(12f, .28f * length);
        float size = MathF.Min(maxSize, (length - grip) / 46f);
        for (int i = 0; i < room.Length && i * Step <= length; i++)
        {
            if (room[i] >= 13f * size) continue;
            size = MathF.Min(size, Fit(i * Step, length, room[i]));
        }
        return size;
    }

    // Подбираем положение по площади видимого силуэта. Это не даёт длинному
    // тонкому лучу без головы появляться при выстреле в пол под острым углом.
    private static void FitBody(ReadOnlySpan<float> room, float limit, float maxSize,
        out float reach, out float scale)
    {
        // Если даже у руки нет места, оставляем свечение на герое.
        reach = 0f;
        scale = 0f;
        float best = 0f;
        for (float length = limit; length > 2f && length * maxSize > best; length -= Step)
        {
            float size = Capacity(room, length, maxSize);
            if (length * size <= best) continue;
            best = length * size;
            reach = length;
            scale = size;
        }
    }

    // Размер подбирается по неподвижной оси. Колебания ограничиваем уже
    // после этого, чтобы дух у стены не сжимался и не раздувался каждый цикл.
    internal static void Solve(Vector2 origin, Vector2 aim, float limit, float maxSize, float bob,
        ref float reach, ref float scale, out float swing)
    {
        int count = 1 + (int)(limit / Step);
        Span<float> room = stackalloc float[count];
        Span<float> positive = stackalloc float[count];
        Span<float> negative = stackalloc float[count];
        // Если вдоль прицела свободно, используем часть обычного покачивания,
        // чтобы приподнять голову над полом или опустить под потолком.
        float plus = ClotAngle * .8f, minus = plus;
        float wanted = limit;
        Vector2 normal = new Vector2(-aim.Y, aim.X);
        int used = 0;
        for (int i = 0; i < count; i++)
        {
            float x = i * Step;
            Vector2 point = origin + aim * x;
            if (Solid(point))
            {
                while (x >= 1f && Solid(origin + aim * (x - 1f))) x -= 1f;
                limit = MathF.Max(0f, x - Gap);
                break;
            }
            float extent = 13f * maxSize + ClotAngle * x + Gap;
            positive[i] = Room(point, normal, extent);
            negative[i] = Room(point, -normal, extent);
            if (i > 0)
            {
                float width = Width(x, limit, maxSize);
                plus = MathF.Min(plus, (positive[i] - width) / x);
                minus = MathF.Min(minus, (negative[i] - width) / x);
            }
            used++;
        }

        // Последняя дробная часть шага тоже не должна заходить в блок.
        if (limit > 0f && Solid(origin + aim * limit))
            limit = MathF.Max(0f, (used - 1) * Step - Gap);

        // При прямом ударе в стену или в тесном проходе не уводим прицел.
        // Угол выбираем независимо от кадра, чтобы размер не пульсировал.
        float bias = 0f;
        if (limit == wanted && used > 1)
        {
            if (plus < 0f && minus > 0f) bias = -MathF.Min(-plus, minus);
            if (minus < 0f && plus > 0f) bias = MathF.Min(-minus, plus);
            // Сводим поправку к нулю, когда кончик приближается к блоку.
            float endRoom = MathF.Min(positive[used - 1], negative[used - 1]);
            bias *= MathHelper.Clamp(endRoom / 16f, 0f, 1f);
        }
        for (int i = 0; i < used; i++)
        {
            float offset = bias * i * Step;
            room[i] = MathF.Min(positive[i] - offset, negative[i] + offset);
        }
        // Каждый тик сначала находим цель для ПОЛНОЙ длины, независимо от предыдущего
        // кадра. Затем ограничиваем только скорость выхода из тесного пространства.
        ReadOnlySpan<float> profile = room.Slice(0, used);
        FitBody(profile, limit, maxSize, out float target, out float size);
        if (maxSize >= HeadScale && reach > 0f)
        {
            float next = MathF.Min(target, reach + 16f);
            if (next < target) size = Capacity(profile, next, size);
            reach = next;
            scale = MathF.Min(size, scale + .24f);
        }
        else
        {
            reach = target;
            scale = size;
        }

        // Рисунок, свет и урон используют один угол в исходном диапазоне.
        float angle = MathF.Abs(bob - bias);
        for (int i = 1; i < used && i * Step <= reach; i++)
        {
            float x = i * Step;
            float available = bob >= bias ? positive[i] - bias * x : negative[i] + bias * x;
            float space = available - Width(x, reach, scale);
            angle = MathF.Min(angle, MathF.Max(0f, space / x));
        }
        swing = bias + (bob < bias ? -angle : angle);
    }
}

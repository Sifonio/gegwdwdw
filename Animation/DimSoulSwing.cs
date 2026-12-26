using Microsoft.Xna.Framework;
using static System.MathF;
using static gegwdwdw.Animation.Motion;

namespace gegwdwdw.Animation;

internal static partial class Art
{
    private static void Soul(Canvas c, int stage, float t)
    {
        bool fin = stage == 2;
        float sign = stage == 1 ? -1f : 1f;
        float q = Ease(.175f, fin ? .85f : .685f, t);
        float energy = Ease(.155f, .29f, t) * (1f - Ease(fin ? .77f : .625f, 1f, t));

        // Угол прохода дуги: 3.8f вместо 3.34f делает обычный взмах шире по дуге (финальный 7.98f уже крутится >360°)
        float angle = -1.94f + (fin ? 7.98f : 2.5f) * q;

        // Длина светящегося шлейфа (было 4.75f : 3.28f)
        float sweep = Min(fin ? 5.2f : 3.7f, angle + 1.94f);

        // Радиус дуги в пикселях (было 58f : 53f) - увеличивает общую ширину и дальность взмаха
        float radius = fin ? 116f : 106f;

        if (energy > .025f)
        {
            float start = sign * (angle - sweep);

            // Толщина 3 слоев следа (число перед цветом - ширина ленты в пикселях):
            // 1. Синее тело: ширина 28f (было 19f), отступ внутрь radius - 11f (было - 8f)
            Ribbon(c, Vector2.Zero, start, sweep * sign, radius - 11f, 28f, Blue, energy, 26);

            // 2. Голубой основной срез: ширина 15f (было 10f)
            Ribbon(c, Vector2.Zero, start, sweep * sign, radius, 15f, Ice, energy, 30);

            // 3. Тонкая внешняя кромка: ширина 3f (было 2f), отступ наружу radius + 5f (было + 4f)
            Ribbon(c, Vector2.Zero, start - .11f * sign, sweep * sign * .89f, radius + 5f, 3f, Ice, energy * .68f, 24);

            // Осколки расходятся с края среза по касательной (автоматически подстраиваются под новый radius)
            for (int i = 0; i < 13; ++i)
            {
                float f = (i + .5f) / 13f;
                Vector2 v = Unit(start + sign * sweep * f);
                Vector2 a = v * (radius + 2f + (i * 7 % 11) * (1f - f));
                Vector2 b = a + new Vector2(-v.Y, v.X) * sign * (2f + (i % 3) * 2f);
                c.Stroke(a, b, 1.3f, (i % 3 == 0 ? White : Ice) * (energy * (1f - f * .6f)));
            }
        }
        if (fin)
        {
            float pulse = Ease(.16f, .38f, t) * (1f - Ease(.69f, .99f, t));
            for (int i = 0; i < 3; ++i)
            {
                float a = t * 2.7f + i * PI * 2f / 3f;
                // Вихрь вокруг финального удара: 40f и 35f (было 35f и 31f)
                float r = 40f + t * 35f;
                Ribbon(c, Vector2.Zero, a, 1.58f, r, 3.2f, Ice, .64f * pulse, 13);
                Vector2 p = Unit(a) * r;
                Star(c, p, 5f, a + .78f, Ice, pulse);
                c.Blade(p - Unit(a + PI * .5f) * 16f, a + PI * .5f, .65f, Ice * (.48f * pulse), true);
            }
            // Сдвинули точку искр вперед под новый радиус (было 48)
            Sparks(c, new Vector2(56, 0), (t - .395f) / .575f, 0, Ice, 18, 5.3f, 33f);
        }
        else Sparks(c, new Vector2(52, -2), (t - .44f) / .53f, sign * .72f, Ice, 9, 3.15f, 28f); // было 45
    }
}

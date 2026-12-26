using Microsoft.Xna.Framework;
using static System.MathF;

namespace gegwdwdw.Animation;

public enum WeaponKind { Sword, Claws, Dagger, Scythe}

// Все координаты локальны. Ось X направлена к курсору, Y поперёк атаки.
// Сервер, клиент и демонстрационный рендер используют одну модель движения.
internal readonly struct Pose
{
    internal readonly float Angle, Arm, Scale, Reach;
    internal readonly Vector2 Hand, Grip, Tip;
    internal Pose(float angle, float arm, float scale, float length, float slide = 0f, float stretch = 1f)
    {
        Angle = angle;
        Arm = arm;
        Scale = scale;
        Hand = Motion.Unit(arm) * (14f * stretch);
        Grip = Hand + Motion.Unit(angle) * slide;
        Tip = Grip + Motion.Unit(angle) * (length * scale);
        Reach = Tip.Length();
    }
}

internal static class Motion
{
    internal static Vector2 Unit(float angle) => new(Cos(angle), Sin(angle));
    internal static float Sat(float u) => System.Math.Clamp(u, 0f, 1f);
    internal static float Ease(float from, float to, float t)
    {
        float s = Sat((t - from) / (to - from));
        return s * s * (3f - 2f * s);
    }

    internal static float Power(WeaponKind kind, int step) => step == 2 ? kind switch
    {
        WeaponKind.Sword => 1.5f,
        WeaponKind.Claws => 0.8f,
        WeaponKind.Scythe => 1.65f,
        _ => 0.625f
    } : 1f;

    // Порядковый номер взмаха внутри одной атаки. -1 означает безопасный кадр.
    internal static int Window(WeaponKind kind, int step, float t)
    {
        if (kind == WeaponKind.Dagger)
        {
            if (step < 2) return t >= .235f && t < .62f ? 0 : -1;
            if (t >= .105f && t < .294f) return 0;
            if (t >= .372f && t < .561f) return 1;
            if (t >= .639f && t < .84f) return 2;
            return -1;
        }
        if (kind == WeaponKind.Claws && step == 2)
        {
            if (t >= .145f && t < .45f) return 0;
            if (t >= .5f && t < .835f) return 1;
            return -1;
        }
        return t >= .19f && t < (step == 2 ? .845f : .685f) ? 0 : -1;
    }

    internal static int Pass(WeaponKind kind, int step, float t) =>
        step != 2 ? 0 : kind switch
        {
            WeaponKind.Claws => t < .47f ? 0 : 1,
            WeaponKind.Dagger => t < .32f ? 0 : t < .587f ? 1 : 2,
            _ => 0
        };

    internal static Vector2 Pivot(WeaponKind kind) => kind switch
    {
        WeaponKind.Sword => new Vector2(6f, 26f),
        WeaponKind.Claws => new Vector2(7f, 36f),
        WeaponKind.Scythe => new Vector2(8f, 40f),
        _ => new Vector2(5f, 21f)
    };
    internal static float Offset(WeaponKind kind) => kind == WeaponKind.Claws ? 1.29f : PI / 4f;

    internal static Pose At(WeaponKind kind, int step, float t)
    {
        t = Sat(t);
        if (kind == WeaponKind.Sword)
        {
            bool finale = step == 2;
            float sign = step == 1 ? -1f : 1f;
            float a = -.84f - 1.10f * Ease(0, .185f, t)
                // 3.8f (было 3.34f) - должно совпадать с числом в DimSoulSwing.cs
                + (finale ? 7.98f : 2.5f) * Ease(.175f, finale ? .85f : .685f, t)
                - (finale ? .45f : .61f) * Ease(finale ? .83f : .67f, 1f, t);
            float extension = Ease(.14f, .34f, t) - Ease(.68f, .96f, t);
            float lag = Sin(PI * Sat((t - .175f) / (finale ? .675f : .51f)));

            // 42f (было 34f) - расчетная длина клинка под новый radius (62f / 68f)
            return new Pose(sign * a, sign * (a + .29f * lag), 1.02f + extension * (finale ? .24f : .13f), 68f);
        }

        if (kind == WeaponKind.Claws)
        {
            float a;
            if (step == 2)
                a = -1.12f - .42f * Ease(0, .14f, t) + 2.81f * Ease(.14f, .46f, t)
                    - 2.74f * Ease(.49f, .84f, t) + .80f * Ease(.83f, 1, t);
            else
                a = (step == 1 ? -1 : 1) * (-.68f - .74f * Ease(0, .16f, t)
                    + 2.68f * Ease(.16f, .66f, t) - .59f * Ease(.67f, 1, t));

            a *= 0.3f; // Делает дугу взмаха шире 

            return new Pose(a, a * .88f, .94f + .12f * (1f - Min(1f, Abs(a))), 180f);
        }

        if (kind == WeaponKind.Scythe)
        {
            bool finale = step == 2;
            float sign = step == 1 ? -1f : 1f;
            float a = -1.05f - 1.10f * Ease(0f, .19f, t)
                + (finale ? 8.35f : 3.95f) * Ease(.19f, finale ? .85f : .69f, t)
                - (finale ? .45f : .55f) * Ease(finale ? .84f : .68f, 1f, t);
            float extension = Ease(.16f, .36f, t) - Ease(.68f, .96f, t);
            float lag = Sin(PI * Sat((t - .19f) / (finale ? .66f : .50f)));
            return new Pose(sign * a, sign * (a + .32f * lag),
                1.04f + extension * (finale ? .22f : .14f), 46f, 4f * extension);
        }

        // Три выпада разделены короткими возвратами к кисти.
        int pass = Pass(kind, step, t);
        float s = step == 2 ? Sat((t - .051f - .267f * pass) / .267f) : t;
        float attack = Ease(.108f, .395f, s) - Ease(.492f, .955f, s);
        float bias = step == 2 ? (pass == 0 ? -.24f : pass == 1 ? .23f : 0f)
                              : (step == 0 ? -.055f : .055f);
        float wind = (step == 1 ? .56f : -.56f) * (1f - attack);
        float tipAngle = bias + wind * .55f;
        return new Pose(tipAngle, bias + wind, 1f + .08f * attack, 27f,
            -3f + (step == 2 && pass == 2 ? 24f : 17f) * attack, .69f + .31f * attack);
    }
}

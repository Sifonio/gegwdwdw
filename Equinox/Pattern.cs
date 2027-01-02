using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace gegwdwdw.Equinox;

// Имена состояний одновременно используются в логике боя, анимации и проверке попаданий.
internal enum Move
{
    Enter, Thrust, Fan, Rain, Rite, Arrival, Gaze, Sun, Split,
    Pincers, Crown, Weave, Ram, Ascend, Crosses, Meridian, Constellation, Exit, Requiem
}

internal static class Pattern
{
    // 60 тиков в секунду. Здоровье указано до масштабирования сложности.
    internal const int RequiemTicks = 15 * 60;
    internal const int FallStart = 294, EclipseStart = 578, Shatter = 840;
    internal const float CrownRadius = 450f;
    internal const int Health = 180000, EyeHealth = 21600;
    internal const int Call = 68, Twin = 30, Final = 15;
    internal const int Open = 22, Close = 158, RiteFirst = 52, RiteSecond = 115;
    internal const int SunOn = 48, SunOff = 183, SunFirst = 40, SunSecond = 111;
    internal const int AimLock = 34, Launch = 62, Brake = 90;
    internal const int GazeFire = 42, BeamWarn = 38, BeamLife = 62;
    internal const int LanceWarn = 22, FeatherWarn = 25, Fade = 9;
    internal const float LanceSpeed = 26f, FeatherSpeed = 21f, DashSpeed = 36f;
    internal const float Sweep = 1.82f, BeamRange = 2350f, Reach = 2400f;
    internal const float MinRange = 352f, BladeTip = 198f, Grip = 76f, BladeOffset = 48f;
    // Те же моменты используются при броске и в анимации кисти.
    internal const int ThrustFirst = 26, ThrustSecond = 47, ThrustLast = 68;
    internal const int FanFirst = 30, FanSecond = 60, FanLast = 84;
    internal const int CrownFirst = 27, CrownSecond = 66;
    internal const int CrossFirst = 12, CrossSecond = 49, CrossLast = 86;
    internal const int MeridianFirst = 16, MeridianSecond = 60;
    internal const int StarsFirst = 14, StarsSecond = 56, StarsLast = 98;
    internal const int SpiralInterval = 9, LoomInterval = 39, RingInterval = 68;
    internal const int Recovery = 15;

    // Солнце всегда предшествует первому окну уязвимости. Перед ним и
    // перед тараном очищаем снаряды от предыдущего приёма в Aster.Begin.
    private static readonly Move[] First =
        { Move.Thrust, Move.Fan, Move.Rain, Move.Rite, Move.Fan };
    private static readonly Move[] Second =
        { Move.Sun, Move.Rite, Move.Fan, Move.Sun, Move.Gaze, Move.Rite, Move.Thrust,
          Move.Sun, Move.Rain, Move.Rite, Move.Gaze };
    private static readonly Move[] Third =
        { Move.Pincers, Move.Ram, Move.Fan, Move.Crown, Move.Thrust, Move.Weave, Move.Ram, Move.Rain, Move.Fan };
    private static readonly Move[] ThirdTogether =
        { Move.Pincers, Move.Sun, Move.Ram, Move.Fan, Move.Gaze, Move.Sun, Move.Weave,
          Move.Crown, Move.Ram, Move.Sun, Move.Rain, Move.Thrust, Move.Fan };
    private static readonly Move[] Last = { Move.Crosses, Move.Meridian, Move.Constellation };
    private static readonly Move[] LastTogether =
        { Move.Crosses, Move.Sun, Move.Meridian, Move.Gaze, Move.Constellation, Move.Sun, Move.Meridian };

    internal static Move At(int phase, int step, bool together)
    {
        Move[] list = phase switch
        {
            1 => First, 2 => Second, 3 => together ? ThirdTogether : Third,
            _ => together ? LastTogether : Last
        };
        return list[step % list.Length];
    }

    internal static int Duration(Move m) => m switch
    {
        Move.Requiem => RequiemTicks,
        Move.Enter => 66, Move.Arrival => 54, Move.Split => 64, Move.Ascend => 198,
        // +0,25 с между началами соседних приёмов. Переходы фаз, рывок,
        // отключение крыльев и уязвимость Сущего имеют свои прежние границы.
        Move.Thrust => 114 + Recovery, Move.Fan => 132 + Recovery, Move.Rain => 126 + Recovery,
        Move.Rite => 184 + Recovery, Move.Gaze => GazeFire + BeamWarn + BeamLife + Fade + Recovery,
        Move.Sun => 196 + Recovery, Move.Pincers => 124 + Recovery, Move.Crown => 123 + Recovery,
        Move.Weave => 120 + Recovery, Move.Ram => 116 + Recovery, Move.Crosses => 138 + Recovery,
        Move.Meridian => 119 + Recovery, Move.Constellation => 148 + Recovery,
        _ => 90
    };

    // Доли проверяются от фактического максимума после масштабирования под игроков.
    internal static int Floor(int phase, int max) => phase switch
    {
        1 => max * Call / 100, 2 => max * Twin / 100, 3 => max * Final / 100, _ => 0
    };
    internal static int Next(int phase, int hp, int max, bool alive) =>
        phase < 4 && (hp <= Floor(phase, max) || (phase == 2 && !alive)) ? phase + 1 : phase;

    internal static float Ease(float a, float b, float t)
    {
        float s = MathHelper.Clamp((t - a) / (b - a), 0, 1);
        return s * s * (3 - 2 * s);
    }

    // Сближение с ограничением скорости и ускорения. Нет телепортации при смене цели.
    internal static Vector2 Steer(Vector2 delta, Vector2 v, float speed)
    {
        Vector2 wanted = Clamp(delta * .084f, speed);
        return v + Clamp((wanted - v) * .19f, 1.65f);
    }

    internal static Vector2 Clamp(Vector2 v, float length) =>
        v.LengthSquared() > length * length ? v.SafeNormalize(Vector2.Zero) * length : v;
}

using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using static gegwdwdw.Equinox.Pattern;

namespace gegwdwdw.Equinox;

public sealed partial class Aster
{
    // Одинаковая величина замаха для скелета, оружия и следа.
    internal float Pose => Act switch
    {
        Move.Ram => Ease(12, Launch - 8, Tick) * (1 - Ease(Brake, Duration(Act) - 2, Tick)),
        Move.Fan or Move.Thrust or Move.Crown or Move.Rain or Move.Pincers or Move.Weave =>
            Ease(3, 26, Tick) * (1 - Ease(82, Duration(Act) - 2, Tick)),
        _ => 0
    };

    internal float Cast => Act switch
    {
        Move.Rite => Ease(0, 40, Tick) * (1 - Ease(Close, Duration(Act), Tick)),
        Move.Sun => Ease(0, SunOn, Tick) * (1 - Ease(SunOff, Duration(Act), Tick)),
        Move.Gaze => Ease(0, GazeFire, Tick) * (1 - Ease(126, Duration(Act), Tick)),
        Move.Ascend => Ease(0, 47, Tick) * (1 - Ease(146, Duration(Act), Tick)),
        Move.Crosses or Move.Meridian or Move.Constellation =>
            Ease(0, 16, Tick) * (1 - Ease(Duration(Act) - 24, Duration(Act), Tick)),
        _ => 0
    };

    // Отрицательное смещение отводит кисть, положительное завершает бросок.
    internal float Throw(int side)
    {
        float Pulse(int at) => Ease(at - 12, at - 5, Tick) * -.5f + 1.5f * Ease(at - 5, at + 1, Tick)
                              - Ease(at + 1, at + 12, Tick);
        return Act switch
        {
            Move.Thrust => side < 0 ? Pulse(ThrustFirst) + Pulse(ThrustLast) + (TwinBlades ? 0 : Pulse(ThrustSecond))
                                     : TwinBlades ? Pulse(ThrustSecond) : 0,
            Move.Fan => side < 0 ? Pulse(FanFirst) + (TwinBlades ? Pulse(FanLast) : Pulse(FanSecond))
                                  : TwinBlades ? Pulse(FanSecond) : 0,
            Move.Crown => Pulse(side < 0 ? CrownFirst : CrownSecond),
            Move.Crosses => Pulse(CrossFirst) + Pulse(CrossSecond) + Pulse(CrossLast),
            Move.Meridian => Pulse(MeridianFirst) + Pulse(MeridianSecond),
            Move.Constellation => Pulse(StarsFirst) + Pulse(StarsSecond) + Pulse(StarsLast),
            _ => 0
        };
    }

    internal Vector2 Hand(int side)
    {
        float ram = Act == Move.Ram ? Pose : 0;
        float swing = Act == Move.Ram ? 0 : Pose;
        float lift = Cast;
        float pulse = Throw(side);
        float high = Act == Move.Rite ? 90 : Act == Move.Gaze ? 43 : 73;
        Vector2 hand = new(side * (106f - 18f * swing - (Act == Move.Rite ? 47 : 21) * lift),
            33f + 5f * MathF.Sin(Tick * .072f + side) - high * lift - 33f * swing);
        hand += Direction * (36f * swing + 27f * pulse);
        Vector2 across = new(-Direction.Y, Direction.X);
        return NPC.Center + Vector2.Lerp(hand, Direction * Grip + across * (side * BladeOffset), ram);
    }

    private void Fire(Form kind, Vector2 center, Vector2 direction, int strength, int sign = 1)
    {
        if (!Host) return;
        int damage = NPC.GetAttackDamage_ForProjectiles(strength, (int)(strength * .84f));
        Projectile.NewProjectile(NPC.GetSource_FromAI(), center, direction.SafeNormalize(Vector2.UnitY),
            ModContent.ProjectileType<AstralStrike>(), damage, 2f, Main.myPlayer,
            sign * (int)kind, 0, NPC.whoAmI);
    }

    private static bool ClearOrigin(Vector2 origin)
    {
        for (int i = 0; i < Main.maxPlayers; i++)
        {
            Player other = Main.player[i];
            if (other.active && !other.dead && !other.ghost &&
                Vector2.DistanceSquared(origin, other.Center) < MinRange * MinRange) return false;
        }
        return true;
    }

    // Даже при телепорте цели или смене игрока веер никогда не рождается на персонаже.
    // Если кисть занята, открываем видимые врата на свободном участке окружности.
    private bool TryOrigin(Player p, int side, out Vector2 origin)
    {
        origin = Hand(side);
        Vector2 delta = origin - p.Center;
        if (delta.LengthSquared() <= 770f * 770f && ClearOrigin(origin)) return true;
        Vector2 away = delta.LengthSquared() > 80f * 80f ? delta.SafeNormalize(-Direction) : -Direction;
        for (int ring = 0; ring < 2; ring++)
        {
            for (int j = 0; j < 12; j++)
            {
                int turn = (j + 1) / 2 * ((j & 1) == 0 ? 1 : -1);
                origin = p.Center + away.RotatedBy(Side * turn * MathHelper.TwoPi / 12) * (450 + 220 * ring);
                if (ClearOrigin(origin)) return true;
            }
        }
        return false;
    }

    // Упреждение учитывает и задержку разметки, и подлёт. Дальше ось неизменна.
    private static Vector2 Intercept(Player p, Vector2 origin, bool lance, float lead)
    {
        float wait = lance ? LanceWarn : FeatherWarn;
        float speed = lance ? LanceSpeed : FeatherSpeed;
        Vector2 target = p.Center;
        for (int i = 0; i < 3; i++)
        {
            float ticks = wait + Vector2.Distance(origin, target) / speed;
            target = p.Center + Clamp(p.velocity * (ticks * lead), 620f);
        }
        return (target - origin).SafeNormalize((p.Center - origin).SafeNormalize(Vector2.UnitY));
    }

    private void Volley(Player p, int side, int halfCount, float spread, float lead, float offset = 0)
    {
        if (!TryOrigin(p, side, out Vector2 origin)) return;
        Vector2 aim = Intercept(p, origin, halfCount == 0, lead);
        for (int j = -halfCount; j <= halfCount; j++)
        {
            Form kind = halfCount == 0 ? Form.Lance : j == 0 ? Form.FanCore : Form.Feather;
            Fire(kind, origin, aim.RotatedBy(j * spread + offset), 57, -side);
        }
    }

    // Игрок может лететь вдоль ряда или стоять на месте другого участника.
    // Отступаем по той же прямой, сохраняя интервалы между траекториями.
    private void Lane(Vector2 at, Vector2 axis, int side)
    {
        for (int i = 0; i < 6; i++, at -= axis * 160)
        {
            if (!ClearOrigin(at)) continue;
            Fire(Form.Lance, at, axis, 56, side);
            return;
        }
    }

    private void Row(Vector2 target, int side, float slope, int count, float spacing, float offset)
    {
        Vector2 axis = new Vector2(slope, 1f).SafeNormalize(Vector2.UnitY);
        for (int j = -count; j <= count; j++)
            Lane(target + new Vector2(j * spacing + offset, 0) - axis * 480, axis, side);
    }

    // Вторая волна смещена на полшага. При выходе за край возвращаем сетку
    // к игроку целым числом шагов, чтобы проходы всё равно поменялись местами.
    private void Curtain(Player p, bool solar, bool second)
    {
        float gap = solar ? 176 : 164;
        float x = p.Center.X + MathHelper.Clamp(p.velocity.X * 32f, -380, 380);
        if (!second) gridX = x;
        else gridX += MathF.Round((x - gridX) / gap) * gap + Side * gap * .5f;
        for (int j = -5; j <= 5; j++)
        {
            Vector2 point = new(gridX + j * gap, p.Center.Y);
            Fire(solar ? Form.SunRay : Form.Curtain, point, Vector2.UnitY, solar ? 54 : 62,
                solar || (j & 1) == 0 ? 1 : -1);
        }
    }

    private float gridX; // Нужна только серверу, клиенты получают готовые координаты разломов.

    private void Attacks(Player p)
    {
        int t = Tick;
        Vector2 center = p.Center;
        Vector2 lead = center + Clamp(p.velocity * 38f, 520f);
        switch (Act)
        {
            case Move.Thrust:
                if (t == ThrustFirst || t == ThrustLast) Volley(p, -1, 0, 0, 1);
                if (t == ThrustSecond) Volley(p, TwinBlades ? 1 : -1, 0, 0, .48f);
                break;
            case Move.Fan:
                if (t == FanFirst) Volley(p, -1, TwinBlades ? 4 : 3, .201f, 1);
                if (t == FanSecond) Volley(p, TwinBlades ? 1 : -1, 4, .178f, .52f, Side * .089f);
                if (TwinBlades && t == FanLast) Volley(p, -1, 2, .19f, 1);
                break;
            case Move.Rain:
                if (t == 18 || t == 50 || t == 82)
                {
                    int d = (t == 50 ? -1 : 1) * Side;
                    Row(lead, d, d * (t == 82 ? .62f : .38f), 5, 147, t == 50 ? 73.5f : 0);
                }
                break;
            case Move.Rite:
                if (t == RiteFirst || t == RiteSecond) Curtain(p, false, t == RiteSecond);
                break;
            case Move.Gaze:
                if (t == GazeFire && Eye is NPC e)
                {
                    Vector2 aim = (center + Clamp(p.velocity * 22, 240) - e.Center).SafeNormalize(Vector2.UnitY);
                    Fire(Form.Beam, e.Center, aim.RotatedBy(-Side * Sweep * .5f), 68, Side);
                }
                break;
            case Move.Sun:
                if (t == SunFirst || t == SunSecond) Curtain(p, true, t == SunSecond);
                break;
            case Move.Pincers:
                if (t == 18 || t == 49 || t == 80)
                {
                    int d = t == 49 ? -Side : Side;
                    for (int j = -4; j <= 4; j++)
                        Lane(lead + new Vector2(-490 * d, j * 135 + (t == 49 ? 67 : 0)), Vector2.UnitX * d, d);
                }
                break;
            case Move.Crown:
                if (t == CrownFirst || t == CrownSecond)
                {
                    int d = t == CrownFirst ? -1 : 1;
                    if (!TryOrigin(p, d, out Vector2 origin)) break;
                    Vector2 aim = Intercept(p, origin, false, 1);
                    for (int j = 0; j < 22; j++)
                        Fire(j == 0 ? Form.FanCore : Form.Feather, origin,
                            aim.RotatedBy((j + (d > 0 ? .5f : 0)) * MathHelper.TwoPi / 22), 55, -d);
                }
                break;
            case Move.Weave:
                if (t == 18 || t == 36 || t == 62 || t == 80)
                {
                    int d = (t == 18 || t == 80 ? 1 : -1) * Side;
                    Row(lead, d, .86f * d, 5, 188, t >= 62 ? 94 : 0);
                }
                break;
            case Move.Ram:
                if (t == Launch)
                    for (int d = -1; d <= 1; d += 2)
                        Fire(Form.Blade, Hand(d), Direction, 64, d);
                break;
            case Move.Crosses:
                if (t == CrossFirst || t == CrossSecond || t == CrossLast)
                    Fire(Form.Cross, lead, Vector2.UnitY.RotatedBy((t == CrossFirst ? -.442f : t == CrossSecond ? 0f : .442f) * Side), 63);
                break;
            case Move.Meridian:
                if (t == MeridianFirst || t == MeridianSecond)
                    Fire(Form.GrandCross, lead, Vector2.UnitY.RotatedBy(t == MeridianFirst ? .7854f : 0), 66);
                break;
            case Move.Constellation:
                if (t == StarsFirst || t == StarsSecond || t == StarsLast)
                {
                    int d = t == StarsSecond ? Side : -Side;
                    Fire(Form.Cross, lead, Vector2.UnitY.RotatedBy(.25f * d), 60);
                    Fire(Form.Cross, lead + new Vector2(d * 308, -65), Vector2.UnitY.RotatedBy(-.34f * d), 60);
                }
                break;
        }
    }
}

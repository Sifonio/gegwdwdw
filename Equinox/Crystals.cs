using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static gegwdwdw.Equinox.SkyArt;
using static gegwdwdw.Equinox.Pattern;

namespace gegwdwdw.Equinox;

public sealed partial class AstralStrike
{
    // Смещение от начальной позиции в локальных координатах. Храним в
    // пакете только центр, возраст и начальную ось, в том числе при входе в бой.
    private Vector2 ShardOffset(int frame)
    {
        float t = MathHelper.Clamp(frame, 0, Live);
        if (Kind == Form.Corona)
        {
            float u = t / Live;
            float radius = CrownRadius - 306 * MathF.Sin(MathF.PI * u);
            return Axis0.RotatedBy(Sign * u * 1.37f) * radius - Axis0 * CrownRadius;
        }
        if (Kind == Form.Loom)
        {
            Vector2 normal = new(-Axis0.Y, Axis0.X);
            return Axis0 * (t * 10.1f) + normal * (39 * MathF.Sin(t * .089f));
        }

        float range = t * (5.9f + .037f * t);
        return Axis0.RotatedBy(-Sign * .0092f * t) * (range + 66) - Axis0 * 66;
    }

    private Vector2 ShardStep(int frame) => ShardOffset(frame + 1) - ShardOffset(frame);

    // Не задеваем персонажей, наблюдающих за боем снаружи.
    public override bool CanHitPlayer(Player target) =>
        !Shard || (Parent is Aster boss && boss.ArenaActive && boss.Arena.Contains(target.whoAmI));

    private void DrawCrystal(SpriteBatch b, Vector2 c)
    {
        Color tone = Sign > 0 ? new Color(255, 181, 59) : new Color(57, 214, 255);
        Vector2 v = ShardStep(Math.Max(0, Elapsed)).SafeNormalize(Axis0);
        float alpha = Parent?.Arena?.ShardOpacity(Projectile.Center, v) ?? 1f;
        if (alpha < .01f) return;
        float angle = v.ToRotation() + MathHelper.PiOver2;
        if (Elapsed < 0)
        {
            // До старта кристалл полый. Две засечки сходятся по направлению полёта.
            float k = Charge;
            Vector2 step = ShardOffset(7);
            Line(b, c, c + step, 3f, Shadow * (.48f * k * alpha));
            Line(b, c, c + step, 1.5f, tone * (.82f * k * alpha));
            Chevron(b, c + v * (18 - k * 10), v, 9, tone * ((.56f + .44f * k) * alpha));
            Chevron(b, c - v * (18 - k * 10), -v, 9, tone * ((.56f + .44f * k) * alpha));
            return;
        }

        int travel = Math.Min(Elapsed + 1, Live);
        if (!Active)
        {
            Line(b, c - v * (10 + 13 * Vanish), c, 2, tone * (Vanish * alpha));
            return;
        }
        Vector2 start = ShardOffset(travel);
        Vector2 tail = c + ShardOffset(Math.Max(0, travel - 4)) - start;
        Line(b, tail, c, 5, Shadow * (.42f * alpha));
        Line(b, tail, c, 2, tone * (.71f * alpha));
        Glow(b, c, 22, tone, .48f * alpha);
        Gem(b, c, angle, tone, 1f, alpha);
    }
}

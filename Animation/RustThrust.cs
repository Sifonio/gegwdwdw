using Microsoft.Xna.Framework;
using static System.MathF;
using static gegwdwdw.Animation.Motion;

namespace gegwdwdw.Animation;

internal static partial class Art
{
    private static void Thrust(Canvas c, int stage, float t)
    {
        bool triple = stage == 2;
        // На дальнем выпаде рукоять и ладонь связывает светящаяся нить.
        Pose pose = At(WeaponKind.Dagger, stage, t);
        float stretch = Sat(((pose.Grip - pose.Hand).Length() - 3f) / 11f);
        if (stretch > .02f)
        {
            Vector2 across = Unit(pose.Angle + PI * .5f) * (2.5f * stretch);
            Vector2 mid = Vector2.Lerp(pose.Hand, pose.Grip, .5f);
            c.Stroke(pose.Hand, pose.Grip, 4f, Ember * (.5f * stretch));
            c.Stroke(pose.Hand, pose.Grip, 1.4f, White * stretch);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 bend = mid + across * side;
                c.Stroke(pose.Hand, bend, 1f, Gold * stretch);
                c.Stroke(bend, pose.Grip, 1f, Ice * stretch);
            }
        }

        int count = triple ? 3 : 1;
        for (int j = 0; j < count; j++)
        {
            float u = triple ? (t - .051f - .267f * j) / .267f : t;
            if (u < .09f || u > 1.54f) continue;
            // Угол каждого укола берётся в момент полного выноса кинжала.
            float angle = At(WeaponKind.Dagger, stage, triple ? .16f + .267f * j : .42f).Angle;
            Vector2 dir = Unit(angle), normal = new(-dir.Y, dir.X);
            float push = Ease(.09f, .425f, u);
            float energy = push * (1f - Ease(.49f, triple ? 1.41f : 1f, u));
            if (energy < .02f) continue;
            float length = triple && j == 2 ? 68f : 58f;
            Vector2 head = dir * (16f + (length - 16f) * push);
            Vector2 start = dir * (9f + 32f * Ease(.4f, 1.2f, u));
            c.Stroke(start, head, 9f * energy, Ember * (.3f * energy));
            c.Stroke(start, head, 3f * energy, Gold * (.8f * energy));
            c.Stroke(Vector2.Lerp(start, head, .35f), head, 1.4f, White * energy);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 p = head - dir * 7f + normal * (s * 4f);
                c.Stroke(p - dir * 23f + normal * s * 3f, p, 1.35f, Ice * (energy * .85f));
                c.Stroke(p - dir * 6f, head, 1.6f, Gold * energy);
            }

            // Два расширяющихся эллипса проходят вдоль следа, как кольца сжатия.
            for (int ring = 0; ring < 2; ring++)
            {
                float v = Sat((u - .17f - ring * .15f) / .84f);
                float r = (ring == 0 ? 16f : 11f) * Sqrt(v);
                if (r < 1f) continue;
                Vector2 center = dir * (22f + ring * 13f + v * 12f);
                Vector2 prev = center + dir * r * .33f;
                for (int i = 1; i <= 18; i++)
                {
                    float a = PI * 2f * i / 18f;
                    Vector2 b = center + dir * (r * .33f * Cos(a)) + normal * (r * Sin(a));
                    if (i % 6 != 0) c.Stroke(prev, b, 1.45f, (ring == 0 ? Ice : Gold) * (energy * (1f - v)));
                    prev = b;
                }
            }
            Star(c, head, (j == 2 ? 12f : 7f) * energy, angle + .45f, Gold, energy);
            Sparks(c, dir * (length - 5f), (u - .31f) / (triple ? 1.12f : .67f), angle, Ember, j == 2 ? 14 : 8, 3.05f, 24f);
        }
    }
}

using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static gegwdwdw.Equinox.Pattern;

namespace gegwdwdw.Equinox;

// Одна неподвижная граница на весь финал. Координаты в пикселях мира,
// полуоси общие для движения, свечения кромки и орнамента.
internal sealed class EclipseArena
{
    internal const float RadiusX = 544, RadiusY = 352;
    internal Vector2 Center { get; private set; }
    private readonly bool[] members = new bool[Main.maxPlayers];
    private readonly Vector2?[] lastClear = new Vector2?[Main.maxPlayers];

    internal EclipseArena(Vector2 center) => Center = center;

    internal bool Contains(int id) => (uint)id < Main.maxPlayers && members[id];

    internal void Write(BinaryWriter writer)
    {
        writer.Write(Center.X);
        writer.Write(Center.Y);
        for (int i = 0; i < members.Length; i += 8)
        {
            int bits = 0;
            for (int j = 0; j < 8 && i + j < members.Length; j++)
                if (members[i + j]) bits |= 1 << j;
            writer.Write((byte)bits);
        }
    }

    internal void Read(BinaryReader reader)
    {
        Center = new Vector2(reader.ReadSingle(), reader.ReadSingle());
        for (int i = 0; i < members.Length; i += 8)
        {
            byte bits = reader.ReadByte();
            for (int j = 0; j < 8 && i + j < members.Length; j++)
            {
                members[i + j] = (bits & (1 << j)) != 0;
                if (!members[i + j]) lastClear[i + j] = null;
            }
        }
    }

    // Дальний угол хитбокса, а не только центр персонажа, остаётся внутри.
    private static float Extent(Player player, Vector2 delta)
    {
        float x = (Math.Abs(delta.X) + player.width * .5f) / RadiusX;
        float y = (Math.Abs(delta.Y) + player.height * .5f) / RadiusY;
        return x * x + y * y;
    }

    internal float Proximity(Player p) => Ease(.76f, 1, MathF.Sqrt(Extent(p, p.Center - Center)));

    // Уходящие за край осколки гаснут. Входящие видны заранее даже
    // за ободом, чтобы сохранить время на уклонение.
    internal float ShardOpacity(Vector2 point, Vector2 velocity)
    {
        Vector2 delta = point - Center;
        Vector2 unit = new(delta.X / RadiusX, delta.Y / RadiusY);
        float outside = Ease(1.04f, 1.28f, unit.Length());
        return 1f - outside * (Vector2.Dot(Normal(delta), velocity) > 0 ? 1f : .57f);
    }

    private static Vector2 Normal(Vector2 delta)
        => new Vector2(delta.X / (RadiusX * RadiusX), delta.Y / (RadiusY * RadiusY)).SafeNormalize(Vector2.UnitY);

    // Замедляем только движение наружу. Вдоль обода и обратно можно
    // скользить с обычной скоростью, без урона и принудительного отскока.
    internal void Slow(Player p)
    {
        Vector2 delta = p.Center - Center;
        float k = Ease(.925f, 1f, MathF.Sqrt(Extent(p, delta)));
        if (k <= 0) return;
        Vector2 normal = Normal(delta);
        float speed = Vector2.Dot(p.velocity, normal);
        if (speed > 0) p.velocity -= normal * (speed * .86f * k);
    }

    private bool Clear(Player p, Vector2 center)
    {
        Vector2 corner = center - new Vector2(p.width, p.height) * .5f;
        return WorldGen.InWorld((int)(center.X / 16), (int)(center.Y / 16), 3) &&
            !Collision.SolidCollision(corner, p.width, p.height);
    }

    private Vector2? ReturnPoint(Player p, Vector2 delta)
    {
        // Бинарный поиск ведём только при пересечении. Точность не зависит
        // от длины рывка или дальности телепортации.
        Vector2 radial = delta.SafeNormalize(Vector2.UnitY);
        float lo = 0, hi = RadiusX;
        for (int i = 0; i < 13; i++)
        {
            float mid = (lo + hi) * .5f;
            if (Extent(p, radial * mid) < 1f) lo = mid;
            else hi = mid;
        }
        Vector2 edge = Center + radial * (lo - .5f);
        if (Clear(p, edge)) return edge;
        if (lastClear[p.whoAmI] is Vector2 safe && Extent(p, safe - Center) <= 1 && Clear(p, safe))
            return safe;
        // На случай смены размера персонажа или блоков после последнего шага.
        for (float r = lo - 8; r >= 0; r -= 8)
            if (Clear(p, Center + radial * r)) return Center + radial * r;
        for (int r = 16; r < RadiusX; r += 16)
        for (int j = 0; j < 24; j++)
        {
            Vector2 v = radial.RotatedBy(j * MathHelper.TwoPi / 24) * r;
            if (Extent(p, v) < 1 && Clear(p, Center + v)) return Center + v;
        }
        return null;
    }

    private void Confine(Player p, Vector2 delta)
    {
        if (Extent(p, delta) <= 1f)
        {
            if (Clear(p, p.Center)) lastClear[p.whoAmI] = p.Center;
            return;
        }
        Vector2 normal = Normal(delta);
        float speed = Vector2.Dot(p.velocity, normal);
        if (speed > 0) p.velocity -= normal * speed;
        if (ReturnPoint(p, delta) is not Vector2 inside) return;
        float correction = Vector2.DistanceSquared(p.Center, inside);
        p.Center = inside;
        lastClear[p.whoAmI] = inside;
        if (correction > 32 * 32 || normal.Y * p.gravDir > .5f)
            p.fallStart = p.fallStart2 = (int)(p.position.Y / 16f);
        if (Main.netMode == NetmodeID.Server && correction > 12 * 12)
            NetMessage.SendData(MessageID.PlayerControls, number: p.whoAmI);
    }

    // Сервер определяет участников при входе. Удалённых игроков не затягивает.
    // Проверка в ИИ босса выполняется после движения, включая крюк и рывки.
    internal bool Update(bool host)
    {
        bool changed = false;
        for (int i = 0; i < Main.maxPlayers; i++)
        {
            if (!host && i != Main.myPlayer) continue;
            Player p = Main.player[i];
            bool alive = p.active && !p.dead && !p.ghost;
            if (host)
            {
                bool joined = alive && (members[i] || Extent(p, p.Center - Center) <= 1f);
                if (members[i] != joined)
                {
                    changed = true;
                    members[i] = joined;
                    lastClear[i] = null;
                }
            }
            if (alive && members[i]) Confine(p, p.Center - Center);
        }
        return changed;
    }
}

public sealed class EclipseMovement : ModPlayer
{
    public override void PreUpdateMovement()
    {
        if (!Player.active || Player.dead || Player.ghost || (!Main.dedServ && Main.gameMenu) ||
            (Main.netMode == NetmodeID.MultiplayerClient && Player.whoAmI != Main.myPlayer)) return;
        Aster boss = Aster.Find(NPC.FindFirstNPC(ModContent.NPCType<Aster>()));
        if (boss != null && boss.ArenaActive && boss.Arena.Contains(Player.whoAmI))
            boss.Arena.Slow(Player);
    }
}

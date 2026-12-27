using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.SlimeArms;

// Урон дружественного снаряда регистрирует владелец, а таймером распоряжается
// сервер. В одиночной игре обе операции выполняются без сетевого пакета.
internal static class RapierHit
{
    internal const byte PacketId = 212; // 210 и 211 заняты запросом и снимком фазы.

    // Манекены, мирные существа и служебные метки не служат источником времени.
    // Проверку текущего здоровья не делаем, чтобы зачесть и последний удар.
    private static bool Enemy(NPC n) => !n.friendly && n.type != NPCID.TargetDummy
        && !n.CountsAsACritter && n.chaseable;

    internal static void Notify(SlimeStrike strike, NPC target, int damageDone)
    {
        if (!Enemy(target)) return;
        Player player = Main.player[strike.Projectile.owner];
        PhasePlayer phase = player.GetModPlayer<PhasePlayer>();

        // В форме духа лечим владельца сразу по фактическому урону. Запрос
        // на сокращение отката за этот же удар на сервер не отправляем.
        if (phase.Clock.Active)
        {
            if (TryCredit(strike, target.whoAmI)) phase.HealFromRapier(damageDone);
            return;
        }

        // В готовом состоянии бонус не копится. Откат в сети проверяет сервер.
        if (phase.Clock.Ready || SlimeTuning.ReduceTicks <= 0) return;
        if (Main.netMode == NetmodeID.SinglePlayer)
        {
            Apply(player, strike, target.whoAmI);
            return;
        }

        // Не передаём ни длительность, ни величину отката, ни ID игрока.
        ModPacket packet = strike.Mod.GetPacket();
        packet.Write(PacketId);
        packet.Write(strike.Projectile.identity);
        packet.Write(target.whoAmI);
        packet.Send();
    }

    internal static void Receive(int sender, int identity, int target)
    {
        if ((uint)sender >= Main.maxPlayers || (uint)target >= Main.maxNPCs) return;
        Player p = Main.player[sender];
        NPC n = Main.npc[target];
        if (!p.active || p.dead || p.ghost || p.HeldItem.type != ModContent.ItemType<SpiritRapier>()
            || (!n.active && n.life > 0) || !Enemy(n)) return;

        // Сетевой identity уникален в пределах владельца, локальный whoAmI может отличаться.
        foreach (Projectile shot in Main.ActiveProjectiles)
        {
            if (shot.owner != sender || shot.identity != identity ||
                shot.ModProjectile is not SlimeStrike strike || !strike.IsRapier) continue;

            // Проверяем весь сектор рапиры, чтобы зачесть и верх, и низ дуги.
            // Небольшой запас компенсирует перемещение цели между сетевыми кадрами.
            Vector2 start = p.MountedCenter;
            float aim = shot.velocity.SafeNormalize(Vector2.UnitX * p.direction).ToRotation();
            // Проверяем бонус режима духа на всей увеличенной дальности.
            // 24 пикселя — исходный запас на вынос руки и движение цели.
            float reach = (SlimeTuning.RapierLength + 24f) * SlimeTuning.RapierReachScale;
            for (int i = -8; i <= 8; i++)
            {
                float angle = aim + SlimeTuning.HalfArc * i / 8f;
                float hit = 0f;
                if (!Collision.CheckAABBvLineCollision(n.Hitbox.TopLeft(), n.Hitbox.Size(), start,
                    start + angle.ToRotationVector2() * reach, SlimeTuning.RapierWidth + 18f, ref hit))
                    continue;
                if (Collision.CanHitLine(p.position, p.width, p.height, n.position, n.width, n.height))
                    Apply(p, strike, target);
                break;
            }
            return;
        }
    }

    // Одна цель даёт только один бонус за взмах, даже при повторном вызове.
    private static bool TryCredit(SlimeStrike strike, int target)
    {
        strike.Credited ??= new bool[Main.maxNPCs];
        if (strike.Credited[target]) return false;
        strike.Credited[target] = true;
        return true;
    }

    // Сервер получает только запрос на сокращение отката, без величины урона.
    private static void Apply(Player p, SlimeStrike strike, int target)
    {
        if (!TryCredit(strike, target)) return;
        PhasePlayer phase = p.GetModPlayer<PhasePlayer>();
        if (phase.EquippedDuration <= 0 || p.dead || p.ghost) return;
        if (phase.Clock.ApplyRapierHit()) PhaseNetwork.SendState(phase);
    }
}

using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using gegwdwdw.Content.Buffs;

namespace gegwdwdw.Content.Items.Armor;

public sealed class WhisperSetPlayer : ModPlayer
{
    internal const int DurationSeconds = 2;
    internal const int CooldownSeconds = 10;
    internal const int MaxPercent = 100;
    private const int CooldownTicks = CooldownSeconds * 60;
    private const int RecoveryTicks = CooldownTicks - DurationSeconds * 60;
    internal const byte TriggerPacket = 217;

    // Один обратный отсчёт на игрока. Первые 120 тиков входят в 600 тиков отката.
    private int remaining;
    internal int Percent { get; private set; }
    private bool Equipped => Player.active && !Player.dead && !Player.ghost && WhisperHelmet.WornBy(Player);
    private int ActiveTicks => Percent > 0 ? Math.Max(0, remaining - RecoveryTicks) : 0;

    // PostHurt вызывается у владельца после несмертельного попадания.
    // Damage уже учитывает защиту и снижение урона. Повторный удар не обновляет таймер.
    public override void PostHurt(Player.HurtInfo info)
    {
        if (Player.whoAmI != Main.myPlayer || !Start(info.Damage)) return;
        UpdateIcon();
        if (Main.netMode == NetmodeID.MultiplayerClient)
            SendTrigger();
    }

    private bool Start(int damage)
    {
        if (remaining > 0 || damage <= 0 || !Equipped) return false;
        Percent = Math.Min(damage, MaxPercent);
        remaining = CooldownTicks;
        if (!Main.dedServ)
        {
            for (int i = 0; i < 12; i++)
            {
                Vector2 v = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / 12);
                Dust spark = Dust.NewDustPerfect(Player.Center + v * 8f, DustID.TintableDustLighted,
                    v * 2.4f, 35, new Color(195, 106, 255), 1.05f);
                spark.noGravity = true;
            }
        }
        return true;
    }

    public override void PreUpdate()
    {
        if (remaining <= 0) return;
        remaining--;
        if (remaining <= RecoveryTicks || !Equipped) Percent = 0;
    }

    public override void UpdateDead() => Percent = 0;

    // Учитываем время попадания и для уже выпущенных снарядов, миньонов и непрерывных атак.
    // Урон оружия при создании снаряда не меняем, чтобы бонус не применялся дважды.
    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        if (ActiveTicks > 0 && Equipped)
            modifiers.FinalDamage *= 1f + Percent / 100f;
    }

    // В PvP входящий урон рассчитывает игрок, по которому попали.
    public override void ModifyHurt(ref Player.HurtModifiers modifiers)
    {
        if (!modifiers.PvP || modifiers.DamageSource == null) return;
        int id = modifiers.DamageSource.SourcePlayerIndex;
        if ((uint)id >= Main.maxPlayers || id == Player.whoAmI || !Main.player[id].active) return;
        var attacker = Main.player[id].GetModPlayer<WhisperSetPlayer>();
        if (attacker.ActiveTicks > 0 && attacker.Equipped)
            modifiers.FinalDamage *= 1f + attacker.Percent / 100f;
    }

    public override void PostUpdateEquips()
    {
        if (remaining <= 0) return;
        if (!Equipped) Percent = 0;
        if (Player.whoAmI == Main.myPlayer) UpdateIcon();
        if (Main.dedServ || ActiveTicks == 0) return;

        Lighting.AddLight(Player.Center, .18f, .035f, .29f);
        if (remaining % 5 != 0) return;
        var offset = new Vector2(12f, 0).RotatedBy(remaining * .15f);
        offset.Y *= 1.4f;
        Dust ember = Dust.NewDustPerfect(Player.Center + offset, DustID.TintableDustLighted,
            new Vector2(0, -1.1f * Player.gravDir), 65, new Color(181, 85, 255), .8f);
        ember.noGravity = true;
    }

    // Значок виден только во время усиления. Откат идёт без эффекта в интерфейсе.
    private void UpdateIcon()
    {
        int type = ModContent.BuffType<WhisperFury>();
        int ticks = ActiveTicks;
        if (ticks <= 0 || !Equipped)
        {
            if (Player.HasBuff(type)) Player.ClearBuff(type);
            return;
        }
        if (!Player.HasBuff(type)) Player.AddBuff(type, ticks, quiet: true);
        int index = Player.FindBuffIndex(type);
        if (index >= 0) Player.buffTime[index] = ticks;
    }

    public override void SaveData(TagCompound tag)
    {
        if (remaining > 0) tag["WhisperFuryRecovery"] = remaining;
    }

    public override void LoadData(TagCompound tag)
    {
        remaining = Math.Clamp(tag.GetInt("WhisperFuryRecovery"), 0, CooldownTicks);
        Percent = 0;
    }

    // Для других клиентов достаточно события срабатывания. Пересылка каждый тик не нужна.
    private void SendTrigger(int ignore = -1)
    {
        var packet = Mod.GetPacket();
        packet.Write(TriggerPacket);
        packet.Write((byte)Player.whoAmI);
        packet.Write((byte)Percent);
        packet.Send(-1, ignore);
    }

    internal static void Receive(BinaryReader reader, int sender)
    {
        int id = reader.ReadByte();
        int percent = reader.ReadByte();
        bool server = Main.netMode == NetmodeID.Server;
        if (server) id = sender;
        if ((uint)id >= Main.maxPlayers || id == Main.myPlayer || !Main.player[id].active
            || percent < 1 || percent > MaxPercent)
            return;

        var state = Main.player[id].GetModPlayer<WhisperSetPlayer>();
        if (state.Start(percent) && server) state.SendTrigger(id);
    }
}

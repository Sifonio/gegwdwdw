using System;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static gegwdwdw.PendulumRules;

namespace gegwdwdw;

// 210–213 уже используются фазой, рапирой и возвратом времени. Пакеты маятника имеют собственные номера.
public sealed partial class PendulumPlayer
{
    internal const byte Request = 214, Snapshot = 215;

    // Клиент сообщает только о кнопке. Номер героя, наличие вещи и длительность проверяет сервер.
    private void SendRequest()
    {
        var packet = Mod.GetPacket();
        packet.Write(Request);
        packet.Send();
    }

    // Два счётчика помещаются в ushort. Порядок чтения в Receive должен совпадать с Write.
    internal void Write(BinaryWriter writer)
    {
        writer.Write((ushort)ActiveLeft);
        writer.Write((ushort)CooldownLeft);
        writer.Write(keepsPower);
    }

    // Отправляем смену состояния и снимок при подключении. Ежекадровой рассылки нет.
    private void SendState(int to = -1)
    {
        if (Main.netMode != NetmodeID.Server) return;
        var packet = Mod.GetPacket();
        packet.Write(Snapshot);
        packet.Write((byte)Player.whoAmI);
        Write(packet);
        packet.Send(to);
    }

    public override void SyncPlayer(int toWho, int fromWho, bool newPlayer) => SendState(toWho);

    // Таймер наблюдателя можно уточнить, не повторяя звук и вспышку. Подключившийся посреди
    // действия увидит нужную секунду анимации, а не новый восьмисекундный запуск.
    internal void Receive(BinaryReader reader)
    {
        bool wasActive = Active;
        ActiveLeft = Math.Min(Duration, (int)reader.ReadUInt16());
        int recovery = Math.Min(Recovery, (int)reader.ReadUInt16());
        CooldownLeft = Active ? 0 : recovery;
        keepsPower = reader.ReadBoolean() && Active;
        if (Alive && !wasActive && ActiveLeft == Duration) Burst(true);
        if (wasActive && !Active)
        {
            Player.ClearBuff(ModContent.BuffType<PriceOfTime>());
            if (Alive) Burst(false);
        }
    }

    internal static bool Handle(byte kind, BinaryReader reader, int sender)
    {
        if (kind == Request)
        {
            if (Main.netMode == NetmodeID.Server && (uint)sender < Main.maxPlayers)
                Main.player[sender].GetModPlayer<PendulumPlayer>().QueueRequest();
            return true;
        }
        if (kind != Snapshot) return false;
        // Сервер игнорирует любые присланные клиентом таймеры.
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            int id = reader.ReadByte();
            if (id < Main.maxPlayers) Main.player[id].GetModPlayer<PendulumPlayer>().Receive(reader);
        }
        return true;
    }
}

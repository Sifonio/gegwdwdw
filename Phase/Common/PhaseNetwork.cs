using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw;

// Точка подключения к основному классу мода — PhaseNetwork.Handle в методе HandlePacket.

public static class PhaseNetwork
{
    // Если эти два номера заняты в основном моде, замени их на два свободных.
    public const byte Request = 210;
    public const byte Snapshot = 211;

    // Клиент сообщает серверу только о нажатии.
    internal static void SendRequest(Mod mod)
    {
        ModPacket packet = mod.GetPacket();
        // Запрос не содержит ID персонажа, длительности или таймера.
        packet.Write(Request);
        packet.Send();
    }

    // Сервер отправляет состояние одному клиенту или всем при toWho = -1.
    internal static void SendState(PhasePlayer phase, int toWho = -1)
    {
        if (Main.netMode != NetmodeID.Server) return;
        ModPacket packet = phase.Mod.GetPacket();
        packet.Write(Snapshot);
        packet.Write((byte)phase.Player.whoAmI);
        phase.Clock.Write(packet);
        packet.Send(toWho);
    }

    // Первый байт уже прочитан в главном классе. false оставляет пакет другим системам мода.
    public static bool Handle(byte kind, BinaryReader reader, int whoAmI)
    {
        // Сервер определяет отправителя по соединению и ставит запрос в очередь.
        if (kind == Request)
        {
            if (Main.netMode == NetmodeID.Server && (uint)whoAmI < Main.maxPlayers)
            {
                Player p = Main.player[whoAmI];
                if (p.active && !p.dead && !p.ghost)
                    p.GetModPlayer<PhasePlayer>().QueueRequest();
            }
            return true;
        }

        // Клиент передаёт номера взмаха и цели. Бонус вычисляется на сервере.
        if (kind == SlimeArms.RapierHit.PacketId)
        {
            if (Main.netMode == NetmodeID.Server)
                SlimeArms.RapierHit.Receive(whoAmI, reader.ReadInt32(), reader.ReadInt32());
            return true;
        }

        // Коды вне диапазона нашей системы оставляем без обработки.
        if (kind != Snapshot) return false;
        // Изменять таймеры сетевым пакетом может только сервер.
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            int id = reader.ReadByte();
            if (id < Main.maxPlayers) Main.player[id].GetModPlayer<PhasePlayer>().Receive(reader);
        }
        return true;
    }
}

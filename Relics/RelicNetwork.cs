using System;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static gegwdwdw.RelicBalance;

namespace gegwdwdw;

// Обмен данными о зарядах и возврате времени. Номера пакетов проверяются в gegwdwdw.cs.
public sealed partial class RelicPlayer
{
    // Номер 212 занят рапирой из SlimeArms. 216 передаёт только видимые заряды. 213 сообщает о попадании по врагу без величины скидки и без номера игрока.
    private const byte VisualPacket = 216, BorrowPacket = 213;
    private ulong lastVisual;
    private ulong nextRequest, nextVisual;

    // В мультиплеере OnHit исполняется на клиенте владельца. Списание с часов делает сервер.
    private void RequestRefund()
    {
        if (Main.netMode == NetmodeID.SinglePlayer) { ApplyRefund(); return; }
        if (Main.GameUpdateCount < nextRequest) return;
        nextRequest = Main.GameUpdateCount + DebtInterval;
        var packet = Mod.GetPacket();
        packet.Write(BorrowPacket);
        packet.Send();
    }

    // Не доверяем присланной длительности или номеру персонажа. Проверяем собственные часы и экипировку.
    private void ApplyRefund()
    {
        if (Clock.Active || !Wears(Relic.TemplePendulum) || State.BorrowLeft <= 0) return;
        int reduction = State.Borrow(Clock.RefundBudget);
        if (reduction <= 0) return;
        Clock.Shorten(reduction);
        PhaseNetwork.SendState(Player.GetModPlayer<PhasePlayer>());
    }

    // Младшие четыре бита вмещают 0..12 попаданий. Снимок для наблюдателей
    // не меняет боевое состояние владельца, который сам рассчитывает входящий урон.
    private ulong Visual() => (ulong)(uint)State.WardHits | ((ulong)State.Witnesses << 4)
        | ((ulong)(State.LastTarget + 1) << 8)
        | ((ulong)(State.LastTarget < 0 ? 0 : State.Book[State.LastTarget].Count) << 16);

    // Обновление уходит при изменении заряда. Секундная сверка исправляет расхождения наблюдателей.
    private void PublishVisuals()
    {
        if (!Owner || Main.netMode != NetmodeID.MultiplayerClient || Main.GameUpdateCount < nextVisual) return;
        ulong now = Visual();
        if (now == lastVisual && (now == 0 || Main.GameUpdateCount % 60 != 0)) return;
        nextVisual = Main.GameUpdateCount + 3;
        lastVisual = now;
        SendVisual(-1, -1);
    }

    // Сериализуем только визуальные счётчики в пакет 216. Получатель читает их в том же порядке.
    private void SendVisual(int to, int ignore)
    {
        var packet = Mod.GetPacket();
        packet.Write(VisualPacket);
        packet.Write((byte)Player.whoAmI);
        packet.Write(Visual());
        packet.Send(to, ignore);
    }

    // Обновление вида у поздно подключившегося участника. Эффекты попадания повторно не вызываются.
    public override void SyncPlayer(int toWho, int fromWho, bool newPlayer)
    {
        if (Main.netMode == NetmodeID.Server && Player.whoAmI != toWho) SendVisual(toWho, fromWho);
    }

    // Запрос времени обрабатывает сервер. Клиент принимает только визуальный снимок другого участника.
    internal static void Handle(byte kind, BinaryReader reader, int sender)
    {
        bool server = Main.netMode == NetmodeID.Server;
        if (kind == BorrowPacket)
        {
            if (!server || (uint)sender >= Main.maxPlayers) return;
            Player p = Main.player[sender];
            if (p.active && !p.dead && !p.ghost) p.GetModPlayer<RelicPlayer>().ApplyRefund();
            return;
        }
        if (kind != VisualPacket) return;
        int claimed = reader.ReadByte();
        int who = server ? sender : claimed;
        ulong packed = reader.ReadUInt64();
        if ((uint)who >= Main.maxPlayers || who == Main.myPlayer || !Main.player[who].active) return;
        var remote = Main.player[who].GetModPlayer<RelicPlayer>();
        if (server && Main.GameUpdateCount < remote.nextVisual) return;
        remote.ReadVisual(packed);
        if (!server) return;
        remote.nextVisual = Main.GameUpdateCount + 2;
        remote.SendVisual(-1, who);
    }

    // Ограничиваем каждый индекс до чтения массива NPC. Эти данные меняются только у наблюдателей.
    private void ReadVisual(ulong data)
    {
        State.SetWardHits((int)(data & 15));
        State.Witnesses = Math.Min(Eyes, (int)((data >> 4) & 15));
        State.CloseBook();
        int target = (int)((data >> 8) & 255) - 1;
        if ((uint)target >= Main.maxNPCs || !Main.npc[target].active) return;
        State.LastTarget = target;
        State.Book[target].Generation = RelicTarget.Serial(Main.npc[target]);
        State.Book[target].Count = Math.Min(Letters, (int)((data >> 16) & 15));
        State.Book[target].Left = Memory;
    }
}

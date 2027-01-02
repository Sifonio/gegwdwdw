using System.IO;
using gegwdwdw.Content.Items.Armor;
using Terraria.ModLoader;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace gegwdwdw
{
    public class gegwdwdw : Mod
    {
        public override void HandlePacket(BinaryReader reader, int whoAmI)
        {
            // Читаем заголовок один раз. Фаза — 210/211, рапира — 212.
            // Возврат времени — 213, Час расплаты — 214/215, видимые заряды — 216.
            byte kind = reader.ReadByte();
            if (kind == WhisperSetPlayer.TriggerPacket)
            {
                WhisperSetPlayer.Receive(reader, whoAmI);
                return;
            }
            if (PhaseNetwork.Handle(kind, reader, whoAmI)) return;
            if (PendulumPlayer.Handle(kind, reader, whoAmI)) return;
            RelicPlayer.Handle(kind, reader, whoAmI);
        }
    }
}
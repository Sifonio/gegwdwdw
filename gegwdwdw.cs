using System.IO;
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
            PhaseNetwork.Handle(reader.ReadByte(), reader, whoAmI);
        }
    }
}
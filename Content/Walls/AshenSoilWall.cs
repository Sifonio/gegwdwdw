using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Walls
{
    public class AshenSoilWall : ModWall
    {
        public override void SetStaticDefaults()
        {
            Main.wallHouse[Type] = true; // Подходит для жилья НИПов
            DustType = DustID.Ash;
            AddMapEntry(new Color(55, 52, 49));
        }
    }
}
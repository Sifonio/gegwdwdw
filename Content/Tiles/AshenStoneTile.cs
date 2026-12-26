using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Tiles
{
    public class AshenStoneTile : ModTile
    {
        public override void SetStaticDefaults()
        {
            Main.tileSolid[Type] = true;
            Main.tileMergeDirt[Type] = true;
            Main.tileBlockLight[Type] = true;

            // Взаимное слияние с пепельной землёй
            int soilType = ModContent.TileType<AshenSoilTile>();
            Main.tileMerge[Type][soilType] = true;
            Main.tileMerge[soilType][Type] = true;

            DustType = DustID.Stone;
            HitSound = SoundID.Tink; // Звук удара киркой по камню
            MinPick = 65;            // Нужна хотя бы кирка из кошмара/багрянца (или поставь 0, если для старта)
            MineResist = 1.5f;

            AddMapEntry(new Color(65, 63, 66));
        }
    }
}
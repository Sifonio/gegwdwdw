using System;
using Terraria.ModLoader;
using gegwdwdw.Content.Tiles;

namespace gegwdwdw.Common.Systems
{
    public class AshenBiomeTileCount : ModSystem
    {
        public int AshenBlockCount;

        public override void TileCountsAvailable(ReadOnlySpan<int> tileCounts)
        {
            AshenBlockCount =
                tileCounts[ModContent.TileType<AshenSoilTile>()] +
                tileCounts[ModContent.TileType<AshenStoneTile>()] +
                tileCounts[ModContent.TileType<AshenGrassTile>()];
        }
    }
}
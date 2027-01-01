using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using gegwdwdw.Content.Biomes;
using gegwdwdw.Content.Tiles;

namespace gegwdwdw.Common.Systems
{
    internal static class AshenBorder
    {
        // На стыке двух биомов большая область SceneMetrics захватывает оба.
        // Сравниваем грунт вблизи конкретной точки, в том числе по берегам озера.
        internal static bool IsAshen(int x, int y, int radius)
        {
            int soil = ModContent.TileType<AshenSoilTile>();
            int grass = ModContent.TileType<AshenGrassTile>();
            int stone = ModContent.TileType<AshenStoneTile>();
            int ash = 0, snow = 0;
            for (int i = Math.Max(1, x - radius); i <= Math.Min(Main.maxTilesX - 2, x + radius); i++)
            for (int j = Math.Max(1, y - radius); j <= Math.Min(Main.maxTilesY - 2, y + radius); j++)
            {
                Tile tile = Main.tile[i, j];
                if (!tile.HasTile || tile.IsActuated) continue;
                int type = tile.TileType;
                if (type == soil || type == stone || type == grass)
                    ash++;
                else if (type is TileID.SnowBlock or TileID.IceBlock or TileID.Slush or
                    TileID.CorruptIce or TileID.HallowedIce or TileID.FleshIce)
                    snow++;
            }
            return ash >= 12 && ash > snow;
        }
    }

    public sealed class AshenWinterSpawns : GlobalNPC
    {
        public override void OnSpawn(NPC npc, IEntitySource source)
        {
            // В обычном пуле Terraria все ванильные виды идут под одним ключом 0.
            // Проверяем выбранный игрой вид только при естественном появлении.
            if (source is not EntitySource_SpawnNPC || npc.type is not (
                NPCID.IceSlime or NPCID.SpikedIceSlime or NPCID.SnowFlinx or NPCID.IceBat or
                NPCID.ZombieEskimo or NPCID.ArmedZombieEskimo or NPCID.UndeadViking or
                NPCID.ArmoredViking or NPCID.IceElemental or NPCID.IcyMerman or NPCID.Wolf or
                NPCID.IceTortoise or NPCID.IceGolem or NPCID.IceMimic or NPCID.Penguin or
                NPCID.PenguinBlack or NPCID.CorruptPenguin or NPCID.CrimsonPenguin or
                NPCID.PigronCorruption or NPCID.PigronCrimson or NPCID.PigronHallow))
                return;

            var point = npc.Bottom.ToTileCoordinates();
            Player player = Main.player[Player.FindClosest(npc.position, npc.width, npc.height)];
            if (AshenBorder.IsAshen(point.X, point.Y, 12) ||
                (player.active && player.InModBiome<AshenBiome>() &&
                 AshenBorder.IsAshen((int)(player.Center.X / 16), (int)(player.Center.Y / 16), 24)))
                npc.active = false;
        }
    }

    public partial class AshenBiomeGen
    {
        private bool clearedIce;
        public override void ClearWorld() => clearedIce = false;
        public override void LoadWorldData(TagCompound tag) => clearedIce = tag.GetBool("clearedIce");
        public override void SaveWorldData(TagCompound tag) => tag["clearedIce"] = clearedIce;

        public override void PostWorldLoad()
        {
            if (!clearedIce) ClearLakeIce();
        }

        // Переходная полоса и старые миры. Проверяем берега озёр один раз,
        // перед входом игроков. Не трогаем опоры, окрашенные тайлы и проводку.
        private void ClearLakeIce()
        {
            if (Main.dungeonX <= 0) return;
            clearedIce = true;
            int width = GetBiomeWidth() + 140;
            int start = Main.dungeonX < Main.maxTilesX / 2 ? Main.dungeonX : Main.dungeonX - width;
            int bottom = Math.Min((int)Main.rockLayer + 120, Main.maxTilesY - 10);
            for (int x = Math.Max(10, start); x <= Math.Min(Main.maxTilesX - 10, start + width); x++)
            for (int y = 40; y <= bottom; y++)
            {
                Tile ice = Main.tile[x, y];
                if (!ice.HasTile || ice.TileType != TileID.BreakableIce || ice.HasActuator ||
                    ice.IsActuated || ice.RedWire || ice.BlueWire || ice.GreenWire || ice.YellowWire ||
                    ice.TileColor != 0 || Main.wallDungeon[ice.WallType])
                    continue;

                Tile above = Main.tile[x, y - 1];
                if (above.HasTile && above.TileType != TileID.WaterDrip) continue;
                Tile below = Main.tile[x, y + 1];
                if (below.LiquidType != LiquidID.Water || below.LiquidAmount == 0 ||
                    !AshenBorder.IsAshen(x, y, 18))
                    continue;

                ice.ClearTile();
                WorldGen.SquareTileFrame(x, y);
            }
        }
    }
}

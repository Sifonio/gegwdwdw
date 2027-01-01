using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using gegwdwdw.Content.Items.Materials;

namespace gegwdwdw.Common;

public sealed class DeadSoulDrop : GlobalNPC
{
    public override void ModifyGlobalLoot(GlobalLoot globalLoot)
    {
        globalLoot.Add(ItemDropRule.ByCondition(new GraveyardKill(), ModContent.ItemType<DeadSoul>(), 1));
    }

    private sealed class GraveyardKill : IItemDropRuleCondition
    {
        public bool CanDrop(DropAttemptInfo info)
        {
            NPC npc = info.npc;
            if (info.IsInSimulation || npc.friendly || npc.townNPC || npc.CountsAsACritter
                || npc.type == NPCID.TargetDummy || (npc.realLife >= 0 && npc.realLife != npc.whoAmI))
                return false;

            return InGraveyard(npc.Center.ToTileCoordinates());
        }

        public bool CanShowItemDropInUI() => false;
        public string GetConditionDescription() => null;
    }

    // Use the enemy's position without changing the player's scene metrics.
    private static bool InGraveyard(Point center)
    {
        int width = Main.buffScanAreaWidth;
        int height = Main.buffScanAreaHeight;
        Rectangle area = new Rectangle(center.X - width / 2, center.Y - height / 2, width, height);
        area = Rectangle.Intersect(area, new Rectangle(0, 0, Main.maxTilesX, Main.maxTilesY));

        int graves = 0, sunflowers = 0;
        for (int x = area.Left; x < area.Right; x++)
        {
            for (int y = area.Top; y < area.Bottom; y++)
            {
                Tile tile = Main.tile[x, y];
                if (!tile.HasTile)
                    continue;

                if (tile.TileType == TileID.Tombstones)
                    graves++;
                else if (tile.TileType == TileID.Sunflower)
                    sunflowers++;
            }
        }

        // A tombstone occupies four tiles, a sunflower eight.
        return graves - sunflowers / 2 >= SceneMetrics.GraveyardTileThreshold;
    }
}

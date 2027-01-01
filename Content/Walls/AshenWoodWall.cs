using gegwdwdw.Content.Items.Placeable;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Walls
{
    public class AshenWoodWall : ModWall
    {
        public override void SetStaticDefaults()
        {
            Main.wallHouse[Type] = true;
            DustType = DustID.WoodFurniture;
            AddMapEntry(new Color(71, 61, 55), ModContent.GetInstance<AshenWoodWallItem>().DisplayName);
        }
    }

    public sealed class AshenWoodWallUnsafe : AshenWoodWall
    {
        public override string Texture => $"{Mod.Name}/Content/Walls/{nameof(AshenWoodWall)}";

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            Main.wallHouse[Type] = false;
            Main.wallBlend[Type] = ModContent.WallType<AshenWoodWall>();
            RegisterItemDrop(ModContent.ItemType<AshenWoodWallItem>());
        }
    }
}

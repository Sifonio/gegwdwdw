using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using gegwdwdw.Content.Gores;
using gegwdwdw.Content.Items.Placeable;

namespace gegwdwdw.Content.Tiles
{
    public class AshenTree : ModTree
    {
        public override TreePaintingSettings TreeShaderSettings => new TreePaintingSettings
        {
            UseSpecialGroups = true,
            SpecialGroupMinimalHueValue = 11f / 72f,
            SpecialGroupMaximumHueValue = 0.25f,
            SpecialGroupMinimumSaturationValue = 0.88f,
            SpecialGroupMaximumSaturationValue = 1f
        };

        public override void SetStaticDefaults()
        {
            GrowsOnTileId = new int[]
            {
                ModContent.TileType<AshenGrassTile>(),
                ModContent.TileType<AshenSoilTile>()
            };
        }

        public override Asset<Texture2D> GetTexture()
            => ModContent.Request<Texture2D>("gegwdwdw/Content/Tiles/AshenTree");

        public override Asset<Texture2D> GetBranchTextures()
            => ModContent.Request<Texture2D>("gegwdwdw/Content/Tiles/AshenTree_Branches");

        public override Asset<Texture2D> GetTopTextures()
            => ModContent.Request<Texture2D>("gegwdwdw/Content/Tiles/AshenTree_Tops");

        public override int DropWood()
            => ModContent.ItemType<AshenWoodItem>();

        public override int SaplingGrowthType(ref int style)
        {
            style = 0;
            return ModContent.TileType<AshenSapling>();
        }

        public override void SetTreeFoliageSettings(int i, int j, Tile tile, int xoffset, ref int treeFrame, int floorY, ref int topTextureFrameWidth, ref int topTextureFrameHeight)
        {
            topTextureFrameWidth = 156;
            topTextureFrameHeight = 156;
        }

        public override int TreeLeaf() => ModContent.GoreType<AshenTreeLeaf>();
        public override int CreateDust() => DustID.Ash;
    }
}
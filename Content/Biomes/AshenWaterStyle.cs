using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Biomes
{
    public class AshenWaterStyle : ModWaterStyle
    {
        public override int ChooseWaterfallStyle()
            => ModContent.GetInstance<AshenWaterfallStyle>().Slot;

        public override int GetSplashDust()
            => DustID.Water_Cavern;

        public override int GetDropletGore()
            => GoreID.WaterDripCavern;

        // Мрачное, приглушённое болотное освещение под водой
        public override void LightColorMultiplier(ref float r, ref float g, ref float b)
        {
            r = 0.54f;
            g = 0.58f;
            b = 0.52f;
        }

        public override Color BiomeHairColor()
            => new Color(78, 86, 72);

        public override byte GetRainVariant()
            => (byte)Main.rand.Next(3);

        public override Asset<Texture2D> GetRainTexture()
            => TextureAssets.Rain;
    }
}
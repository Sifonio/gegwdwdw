using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Graphics.Effects;
using Terraria.ID;
using Terraria.ModLoader;
using gegwdwdw.Common.Systems;

namespace gegwdwdw.Content.Biomes
{
    public class AshenBiome : ModBiome
    {
        public override SceneEffectPriority Priority => SceneEffectPriority.BiomeHigh;

        // Плавная смена воды на загрязнённую при входе в биом
        public override ModWaterStyle WaterStyle => ModContent.GetInstance<AshenWaterStyle>();

        public override int Music => MusicID.Graveyard;

        public override bool IsBiomeActive(Player player)
        {
            bool enoughTiles = ModContent.GetInstance<AshenBiomeTileCount>().AshenBlockCount >= 80;
            bool rightHeight = player.ZoneOverworldHeight || player.ZoneDirtLayerHeight || player.ZoneRockLayerHeight;
            return enoughTiles && rightHeight;
        }

        // Подключаем полноэкранный фон и частицы падающего пепла на поверхности
        public override void SpecialVisuals(Player player, bool isActive)
        {
            if (Main.netMode == NetmodeID.Server || player.whoAmI != Main.myPlayer)
                return;

            bool showSky = isActive && (player.ZoneOverworldHeight || player.Center.Y / 16f < Main.worldSurface + 25f);

            if (SkyManager.Instance["gegwdwdw:AshenSky"] is AshenSky sky)
            {
                if (showSky && !sky.WantsActive)
                    SkyManager.Instance.Activate("gegwdwdw:AshenSky");
                else if (!showSky && sky.WantsActive)
                    SkyManager.Instance.Deactivate("gegwdwdw:AshenSky");
            }

            if (!isActive || !player.ZoneOverworldHeight || Main.gamePaused)
                return;

            if (Main.rand.NextBool(3))
            {
                Vector2 spawnPos = new Vector2(
                    Main.screenPosition.X + Main.rand.Next(-100, Main.screenWidth + 100),
                    Main.screenPosition.Y - 12f
                );

                Dust ash = Dust.NewDustDirect(
                    spawnPos,
                    1,
                    1,
                    DustID.Ash,
                    Main.windSpeedCurrent * 1.6f + Main.rand.NextFloat(-0.4f, 0.4f),
                    Main.rand.NextFloat(0.6f, 1.5f),
                    110,
                    new Color(185, 190, 180),
                    Main.rand.NextFloat(0.75f, 1.15f)
                );
                ash.noGravity = true;
            }
        }
    }

    // Плавное мрачное затемнение освещения мира в Пепельном биоме
    public class AshenBiomeAtmosphere : ModSystem
    {
        private float gloomIntensity;

        public override void ModifySunLightColor(ref Color tileColor, ref Color backgroundColor)
        {
            bool inBiome = Main.LocalPlayer != null && Main.LocalPlayer.active && Main.LocalPlayer.InModBiome<AshenBiome>();
            gloomIntensity = MathHelper.Lerp(gloomIntensity, inBiome ? 1f : 0f, 0.03f);

            if (gloomIntensity > 0.001f)
            {
                Color darkTile = new Color(
                    (byte)(tileColor.R * 0.72f),
                    (byte)(tileColor.G * 0.75f),
                    (byte)(tileColor.B * 0.76f)
                );
                Color darkBg = new Color(
                    (byte)(backgroundColor.R * 0.65f),
                    (byte)(backgroundColor.G * 0.70f),
                    (byte)(backgroundColor.B * 0.72f)
                );

                tileColor = Color.Lerp(tileColor, darkTile, gloomIntensity);
                backgroundColor = Color.Lerp(backgroundColor, darkBg, gloomIntensity);
            }
        }
    }
}
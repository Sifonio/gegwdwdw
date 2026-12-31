using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Biomes
{
    // После подземного фона, но перед стенами, водой, персонажами и тайлами.
    // В этой точке SpriteBatch уже открыт в мировых координатах при обоих режимах освещения.
    [Autoload(Side = ModSide.Client)]
    public sealed class AshenGrottoScene : ModSystem
    {
        private Asset<Texture2D> vista;
        private readonly AshenCaveLighting lighting = new();
        internal static Asset<Texture2D> Decor, Light, Fringe;
        internal static float Strength { get; private set; }

        public override void Load()
        {
            vista = ModContent.Request<Texture2D>("gegwdwdw/Backgrounds/AshenGrotto");
            Decor = ModContent.Request<Texture2D>("gegwdwdw/Content/Biomes/GrottoDecor");
            Fringe = ModContent.Request<Texture2D>("gegwdwdw/Content/Biomes/GrottoFringe");
            Light = ModContent.Request<Texture2D>("gegwdwdw/Content/Biomes/GrottoLight");
            On_Main.DoDraw_WallsTilesNPCs += DrawScene;
        }

        public override void Unload()
        {
            On_Main.DoDraw_WallsTilesNPCs -= DrawScene;
            Strength = 0f;
            Decor = Light = Fringe = null;
            lighting.Release();
            vista = null;
        }

        public override void ClearWorld() => Strength = 0f;

        public override void PostUpdateEverything()
        {
            Player p = Main.LocalPlayer;
            bool underground = p.active && (p.ZoneDirtLayerHeight || p.ZoneRockLayerHeight);
            float depth = p.Center.Y / 16f - (float)Main.worldSurface;
            float target = underground && p.InModBiome<AshenBiome>() && !p.ZoneDungeon
                ? MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((depth - 4f) / 22f, 0f, 1f))
                : 0f;
            Strength += MathHelper.Clamp(target - Strength, -.035f, .025f);
        }

        private void DrawScene(On_Main.orig_DoDraw_WallsTilesNPCs orig, Main self)
        {
            if (Strength > .001f && !Main.gameMenu && Main.BackgroundEnabled && vista.IsLoaded && Light.IsLoaded)
                DrawPanorama(Main.spriteBatch, vista.Value, Strength * (1f - Main.shimmerAlpha));
            orig(self);
        }

        private void DrawPanorama(SpriteBatch batch, Texture2D texture, float opacity)
        {
            int w = Main.screenWidth, h = Main.screenHeight;
            Vector2 camera = Main.screenPosition + new Vector2(w, h) * .5f;
            int clip = Math.Max(0, (int)((Main.worldSurface + 1) * 16 - Main.screenPosition.Y));
            if (clip >= h || opacity <= 0f)
                return;

            // Приближаем арку к центру биома. Зеркальные края без швов для широких экранов.
            int dir = Main.dungeonX < Main.maxTilesX / 2 ? 1 : -1;
            float origin = (Main.dungeonX + dir * (Main.maxTilesX * .05f + 44)) * 16f;
            float depth = MathHelper.Clamp((camera.Y / 16f - (float)Main.worldSurface) /
                Math.Max(1f, (float)(Main.rockLayer - Main.worldSurface) + 60), 0f, 1f);
            int height = (int)Math.Ceiling(h * 1.16f);
            int width = (int)Math.Round(height * (float)texture.Width / texture.Height);
            int left = (int)Math.Round(w * .56f - width * .737f - (camera.X - origin) * .105f);
            int top = (int)((h - height) * (.28f + .66f * depth));
            int srcY = (clip - top) * texture.Height / height;
            Rectangle source = new Rectangle(0, srcY, texture.Width, texture.Height - srcY);
            Color tint = Color.Lerp(new Color(142, 152, 165), new Color(100, 133, 149), depth) * opacity;
            float time = Main.GameUpdateCount / 60f;
            for (int k = (int)Math.Floor(-left / (double)width); left + k * width < w; k++)
            {
                bool flip = (k & 1) != 0;
                int x = left + k * width;
                var dest = new Rectangle(x, clip, width, top + height - clip);
                batch.Draw(texture, dest, source, tint, 0f, Vector2.Zero,
                    flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);

                // Короткие блики на дальней воде и огонёк в пролёте колокольни.
                float bell = x + (flip ? .263f : .737f) * width;
                float y = top + height * .601f;
                if (y > clip + 22)
                    Halo(batch, new Vector2(bell, y), 44, new Color(65, 138, 116, 0) *
                        (opacity * (.22f + .09f * MathF.Sin(time * 1.6f))));
                for (int i = 0; i < 15; i++)
                {
                    float t = time * (1.1f + .1f * (i % 5)) + i * 7.3f;
                    int waterY = top + (int)(height * (.823f + (i * 13 % 34) * .003f));
                    if (waterY < clip) continue;
                    int waterX = x + (int)(width * (.22f + (i * 37 % 55) * .01f) + 4f * MathF.Sin(t));
                    batch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(waterX, waterY, 5 + i % 12, 1),
                        new Color(65, 135, 135, 0) * (opacity * .19f * (1 + MathF.Sin(t))));
                }
            }

            // Два плана спор движутся независимо, без создания Dust за стенами.
            for (int i = 0; i < 76; i++)
            {
                float phase = i * 2.39996f;
                float rate = (i & 1) == 0 ? .26f : .51f;
                float x = Wrap(271.7f * i - camera.X * rate + 13f * MathF.Sin(time * .65f + phase), w + 48) - 24;
                float y = Wrap(113.9f * i - camera.Y * rate - time * (3 + i % 7), h + 48) - 24;
                if (y < clip + 10) continue;
                float a = opacity * (.36f + .27f * MathF.Sin(phase + time * (1 + i % 4 * .2f)));
                int size = 1 + (i % 3 == 0 ? 1 : 0);
                Halo(batch, new Vector2(x, y), 10 * size, new Color(35, 101, 82, 0) * a);
                batch.Draw(TextureAssets.MagicPixel.Value, new Rectangle((int)x, (int)y, size, size),
                    new Color(164, 242, 187, 0) * a);
            }

            // Панорама, блики и споры должны оставаться за породой даже там,
            // где движок пропускает отрисовку полностью тёмных блоков и стен.
            lighting.Draw(batch, clip, opacity);
        }

        internal static void Halo(SpriteBatch batch, Vector2 pos, int size, Color tint)
        {
            batch.Draw(Light.Value, new Rectangle((int)pos.X - size / 2, (int)pos.Y - size / 2, size, size), tint);
        }

        private static float Wrap(float v, int period) => v - MathF.Floor(v / period) * period;
    }
}

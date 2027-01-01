using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent.Drawing;
using Terraria.ID;

namespace gegwdwdw.Content.Biomes
{
    // Один общий отсчёт на угол четырёх тайлов. Между углами видеокарта
    // интерполирует затемнение для каждого пикселя только на дальнем плане.
    internal sealed class AshenCaveLighting
    {
        private Texture2D mask;
        private Color[] pixels;
        private Sample[] previous, current;

        private readonly record struct Sample(float Light, int Weight, float Limit);

        internal void Release()
        {
            Texture2D old = mask;
            mask = null;
            pixels = null;
            previous = current = null;
            if (old != null)
                Main.QueueMainThreadAction(old.Dispose);
        }

        internal void Draw(SpriteBatch batch, int clip, float opacity)
        {
            int width = (Main.screenWidth + 15) / 16 + 2;
            int height = (Main.screenHeight + 15) / 16 + 2;
            GraphicsDevice device = batch.GraphicsDevice;
            if (mask == null || mask.IsDisposed || mask.GraphicsDevice != device ||
                mask.Width != width || mask.Height != height)
            {
                mask?.Dispose();
                mask = new Texture2D(device, width, height, false, SurfaceFormat.Color);
                pixels = new Color[width * height];
                previous = new Sample[width + 1];
                current = new Sample[width + 1];
            }

            Vector2 camera = Main.screenPosition;
            int x0 = (int)MathF.Floor(camera.X / 16f);
            int y0 = (int)MathF.Floor(camera.Y / 16f);
            bool echo = Main.SceneMetrics.EchoMonolith || Main.LocalPlayer.CanSeeInvisibleBlocks;
            SampleRow(previous, x0 - 1, y0 - 1, echo);
            for (int y = 0; y < height; y++)
            {
                SampleRow(current, x0 - 1, y0 + y, echo);
                bool sky = clip > 0 && (y0 + y) * 16 - camera.Y < clip;
                for (int x = 0; x < width; x++)
                {
                    pixels[y * width + x] = sky ? Color.Transparent :
                        Corner(previous[x], previous[x + 1], current[x], current[x + 1], opacity);
                }
                (previous, current) = (current, previous);
            }
            mask.SetData(pixels);

            // Центр текселя совпадает с углом блоков даже при сдвиге камеры.
            Vector2 pos = new Vector2(x0 * 16 - 8, y0 * 16 - 8) - camera;
            // У штатной отрисовки в буфер включён PointClamp. Применяем LinearClamp
            // лишь к карте света и возвращаем режим DoDraw_WallsTilesNPCs.
            SamplerState sampler = Main.DefaultSamplerState;
            bool switchSampler = sampler != SamplerState.LinearClamp;
            if (switchSampler) Restart(batch, SamplerState.LinearClamp);
            try
            {
                batch.Draw(mask, pos, null, Color.White, 0f, Vector2.Zero, 16f, SpriteEffects.None, 0f);
            }
            finally
            {
                if (switchSampler) Restart(batch, sampler);
            }
        }

        private static void Restart(SpriteBatch batch, SamplerState sampler)
        {
            batch.End();
            batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, sampler,
                DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
        }

        private static void SampleRow(Sample[] row, int x0, int y, bool echo)
        {
            for (int i = 0; i < row.Length; i++)
            {
                int x = x0 + i;
                if (!WorldGen.InWorld(x, y, 1))
                {
                    row[i] = default;
                    continue;
                }

                Tile t = Main.tile[x, y];
                ushort wall = t.WallType;
                bool backing = wall != 0 && !Main.wallLight[wall] && !WallID.Sets.Transparent[wall]
                    && (echo || !t.IsWallInvisible);
                bool solid = t.HasUnactuatedTile && Main.tileSolid[t.TileType] && Main.tileBlockLight[t.TileType]
                    && !Main.tileSolidTop[t.TileType] && !t.IsHalfBlock && t.Slope == SlopeType.Solid
                    && TileDrawing.IsVisible(t);

                float light = Lighting.Brightness(x, y);
                if (backing || solid)
                {
                    // Освещённая кромка наследует фон от воздуха. Реальный контур
                    // нарисует спрайт. Тёмная порода блокирует все четыре угла.
                    float limit = MathHelper.SmoothStep(0f, 1f, (light - .004f) * 32f);
                    row[i] = new Sample(0f, 0, limit);
                }
                else
                    row[i] = new Sample(MathHelper.SmoothStep(0f, 1f, light * 5.5f), 1, 1f);
            }
        }

        private static Color Corner(Sample a, Sample b, Sample c, Sample d, float opacity)
        {
            int count = a.Weight + b.Weight + c.Weight + d.Weight;
            if (count == 0) return Color.Black;
            float limit = Math.Min(Math.Min(a.Limit, b.Limit), Math.Min(c.Limit, d.Limit));
            float light = (a.Light + b.Light + c.Light + d.Light) / count;
            float visible = Math.Min(limit, MathHelper.Lerp(1f, light, opacity));
            return new Color(0, 0, 0, (int)MathF.Round(255f * (1f - visible)));
        }
    }
}

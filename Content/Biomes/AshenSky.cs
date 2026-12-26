using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.Graphics.Effects;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Biomes
{
    public class AshenSky : CustomSky
    {
        private bool isActive;
        private float opacity;
        private Asset<Texture2D> skyTexture;

        internal bool WantsActive => isActive;

        public override void Update(GameTime gameTime)
        {
            if (isActive)
                opacity = Math.Min(1f, opacity + 0.025f);
            else
                opacity = Math.Max(0f, opacity - 0.025f);
        }

        public override void Draw(SpriteBatch spriteBatch, float minDepth, float maxDepth)
        {
            // Рисуем ровно один раз за кадр: поверх неба/облаков, но ПОД блоками и деревьями
            if (maxDepth < 0f || minDepth >= 0f || opacity <= 0.001f)
                return;

            skyTexture ??= ModContent.Request<Texture2D>("gegwdwdw/Backgrounds/AshenBg_Full");
            if (!skyTexture.IsLoaded)
                return;

            Texture2D tex = skyTexture.Value;

            // Масштаб по высоте экрана: дом, арка и большое дерево целиком помещаются над землёй
            float scale = ((float)Main.screenHeight / tex.Height) * 0.88f;
            float drawW = tex.Width * scale;
            float drawH = tex.Height * scale;

            // Плавный горизонтальный параллакс при ходьбе
            float parallaxX = 0.20f;
            float scrollX = (Main.screenPosition.X * parallaxX) % drawW;
            if (scrollX < 0f)
                scrollX += drawW;
            float startX = -scrollX;

            // Экранная координата ног персонажа
            float playerFeetScreenY = Main.screenHeight * 0.5f + 22f;
            if (Main.LocalPlayer != null && Main.LocalPlayer.active)
                playerFeetScreenY = Main.LocalPlayer.Bottom.Y - Main.screenPosition.Y;

            // Линия земли (основание дома и корни большого дерева) на текстуре AshenBg_Full — 75% от верха
            const float groundLineRatio = 0.75f;
            const float feetOffsetPx = 10f; // +10 px ниже подошв, чтобы постройки стояли на земле, а не парили

            float drawY = playerFeetScreenY + feetOffsetPx - drawH * groundLineRatio;

            // Подстраиваем яркость под день/ночь, оставляя фон читаемым ночью
            float skyLum = (Main.ColorOfTheSkies.R + Main.ColorOfTheSkies.G + Main.ColorOfTheSkies.B) / (3f * 255f);
            float brightness = MathHelper.Lerp(0.58f, 0.96f, MathHelper.Clamp(skyLum, 0f, 1f));

            Color drawColor = new Color(
                (byte)(242 * brightness),
                (byte)(248 * brightness),
                (byte)(246 * brightness)
            ) * opacity;

            float bottomY = drawY + drawH;

            for (float x = startX - drawW; x < Main.screenWidth + drawW; x += drawW)
            {
                // Основная панорама
                spriteBatch.Draw(
                    tex,
                    new Vector2(x, drawY),
                    null,
                    drawColor,
                    0f,
                    Vector2.Zero,
                    scale,
                    SpriteEffects.None,
                    0f
                );

                // Если ниже основной панорамы остаётся место (например, на обрывах или мостах) —
                // бесшовно продлеваем тёмную болотную воду до самого низа экрана
                if (bottomY < Main.screenHeight)
                {
                    int stripH = (int)(tex.Height * 0.18f);
                    Rectangle bottomSrc = new Rectangle(0, tex.Height - stripH, tex.Width, stripH);
                    float remainingH = Main.screenHeight - bottomY;
                    Vector2 extScale = new Vector2(scale, (remainingH + 2f) / stripH);

                    spriteBatch.Draw(
                        tex,
                        new Vector2(x, bottomY - 1f),
                        bottomSrc,
                        drawColor,
                        0f,
                        Vector2.Zero,
                        extScale,
                        SpriteEffects.FlipVertically,
                        0f
                    );
                }

                // Страховка на случай, если верхний край опустится ниже верха экрана
                if (drawY > 0f)
                {
                    int topStripH = (int)(tex.Height * 0.15f);
                    Rectangle topSrc = new Rectangle(0, 0, tex.Width, topStripH);
                    Vector2 topScale = new Vector2(scale, (drawY + 2f) / topStripH);

                    spriteBatch.Draw(
                        tex,
                        new Vector2(x, 0f),
                        topSrc,
                        drawColor,
                        0f,
                        Vector2.Zero,
                        topScale,
                        SpriteEffects.FlipVertically,
                        0f
                    );
                }
            }
        }

        public override float GetCloudAlpha()
            => MathHelper.Clamp(1f - opacity, 0f, 1f);

        public override void Activate(Vector2 position, params object[] args)
            => isActive = true;

        public override void Deactivate(params object[] args)
            => isActive = false;

        public override void Reset()
            => isActive = false;

        public override bool IsActive()
            => isActive || opacity > 0.001f;
    }

    public class AshenSkySystem : ModSystem
    {
        public override void Load()
        {
            if (!Main.dedServ)
            {
                SkyManager.Instance["gegwdwdw:AshenSky"] = new AshenSky();
            }
        }
    }
}
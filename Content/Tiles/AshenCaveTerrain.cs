using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.GameContent;
using Terraria.ModLoader;
using gegwdwdw.Content.Biomes;
using gegwdwdw.Content.Walls;

namespace gegwdwdw.Content.Tiles
{
    // Декор привязан к форме блока, а не к сохранённым объектам мира.
    // При добыче, укладке блоков или затоплении всё обновляется вместе с тайлами.
    public abstract class AshenCaveTerrain : ModTile
    {
        public override void SetStaticDefaults() => Main.tileLighted[Type] = true;

        private static uint Sample(int x, int y)
        {
            unchecked
            {
                uint h = (uint)x * 0x9E3779B1u ^ (uint)y * 0x85EBCA77u;
                h ^= h >> 16;
                h *= 0x7FEB352Du;
                h ^= h >> 15;
                h *= 0x846CA68Bu;
                return h ^ (h >> 16);
            }
        }

        private static bool Open(int x, int y)
        {
            Tile a = Main.tile[x, y];
            if (a.HasTile || a.LiquidAmount > 0) return false;
            ushort wall = a.WallType;
            return wall == 0 || (!Main.wallDungeon[wall] && (!Main.wallHouse[wall] ||
                wall == ModContent.WallType<AshenStoneWall>() || wall == ModContent.WallType<AshenSoilWall>()));
        }

        private static bool Natural(int i, int j)
        {
            if (j < Main.worldSurface + 12 || !WorldGen.InWorld(i, j, 9)) return false;
            Tile t = Main.tile[i, j];
            return !t.IsActuated && !t.HasActuator && !t.IsTileInvisible && t.TileColor == 0;
        }

        // Для чередования голой породы и больших пятен мха используем разные масштабы.
        private static bool Moss(int i, int j, uint seed) =>
            Sample(i / 8, j / 6) % 5 != 0 || seed % 7 < 2;

        public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
        {
            if (AshenGrottoScene.Strength <= 0f || !Natural(i, j) ||
                (!Open(i, j - 1) && !Open(i, j + 1))) return;

            uint seed = Sample(i, j);
            if (!Moss(i, j, seed)) return;
            float power = (seed % 12 == 0 ? .50f : seed % 3 == 2 ? .28f : .115f) * AshenGrottoScene.Strength;
            r = Math.Max(r, power * .46f);
            g = Math.Max(g, power);
            b = Math.Max(b, power * .82f);
        }

        public override void PostDraw(int i, int j, SpriteBatch batch)
        {
            float strength = AshenGrottoScene.Strength;
            if (strength <= 0f || !Natural(i, j)) return;
            bool up = Open(i, j - 1), down = Open(i, j + 1);
            bool left = Open(i - 1, j), right = Open(i + 1, j);
            if (!up && !down && !left && !right) return;
            if (AshenGrottoScene.Decor?.IsLoaded != true || AshenGrottoScene.Light?.IsLoaded != true) return;

            Tile t = Main.tile[i, j];
            uint seed = Sample(i, j);
            bool moss = Moss(i, j, seed);
            var position = new Vector2(i * 16, j * 16) - Main.screenPosition;
            if (!Main.drawToScreen) position += new Vector2(Main.offScreenRange);
            var light = t.IsTileFullbright ? Color.White : Lighting.GetColor(i, j);
            var shade = new Color(Math.Max((int)light.R, 83), Math.Max((int)light.G, 100),
                Math.Max((int)light.B, 109)) * strength;
            var atlas = AshenGrottoScene.Decor.Value;
            int frame = (int)(seed % 12);
            var edge = new Rectangle(frame * 32, 288, 16, 16);
            var side = new Rectangle(frame * 32 + 16, 288, 16, 12);
            var flip = ((seed >> 8) & 1) == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            float pulse = .68f + .2f * MathF.Sin(Main.GameUpdateCount * .034f + seed % 97);
            var glow = Color.White * (pulse * strength);
            int half = t.IsHalfBlock ? 8 : 0;
            if (t.Slope != SlopeType.Solid)
            {
                if (!moss) return;
                bool upper = t.Slope == SlopeType.SlopeDownLeft || t.Slope == SlopeType.SlopeDownRight;
                if (upper ? !up : !down) return;
                bool rising = t.Slope == SlopeType.SlopeDownRight || t.Slope == SlopeType.SlopeUpLeft;
                for (int k = 0; k < 8; k++)
                {
                    int y = rising ? 14 - 2 * k : 2 * k;
                    var strip = new Rectangle(edge.X + 2 * k, edge.Y, 2, 10);
                    batch.Draw(atlas, position + new Vector2(k * 2, y - 4), strip, shade, 0,
                        Vector2.Zero, 1f, upper ? SpriteEffects.None : SpriteEffects.FlipVertically, 0);
                }
                return;
            }

            if (down && moss && Open(i, j + 2))
            {
                int length = Open(i, j + 3) ? frame : frame / 4 * 4;
                DrawFringe(batch, position + new Vector2(0, 12), length, shade, flip);
            }

            // Длинные силуэты ставим в локальных максимумах: соседние нити не сливаются.
            uint priority = Sample(i, j / 4);
            bool accent = priority > Sample(i - 1, j / 4) && priority > Sample(i + 1, j / 4);
            if (accent && down)
                DrawGrowth(i, j, 1, position, batch, atlas, shade, glow, flip, seed, moss);
            if (accent && up && half == 0)
                DrawGrowth(i, j, -1, position, batch, atlas, shade, glow, flip, seed, moss);

            if (!moss) return;
            if (half == 0)
            {
                if (left)
                    batch.Draw(atlas, position + new Vector2(-4, 16), side, shade,
                        -MathHelper.PiOver2, Vector2.Zero, 1f, SpriteEffects.None, 0);
                if (right)
                    batch.Draw(atlas, position + new Vector2(20, 0), side, shade,
                        MathHelper.PiOver2, Vector2.Zero, 1f, SpriteEffects.None, 0);
            }
            if (up) DrawMat(position + new Vector2(0, half - 6), flip);
            if (down) DrawMat(position + new Vector2(0, 6), flip | SpriteEffects.FlipVertically);

            void DrawMat(Vector2 pos, SpriteEffects effects)
            {
                batch.Draw(atlas, pos, edge, shade, 0, Vector2.Zero, 1f, effects, 0);
                if (frame % 3 != 2) return;
                var lit = edge;
                lit.Y += 304;
                batch.Draw(atlas, pos, lit, glow, 0, Vector2.Zero, 1f, effects, 0);
            }
        }

        private static void DrawFringe(SpriteBatch batch, Vector2 pos, int frame, Color shade, SpriteEffects flip)
        {
            if (AshenGrottoScene.Fringe?.IsLoaded == true)
                batch.Draw(AshenGrottoScene.Fringe.Value, pos, new Rectangle(16 * frame, 0, 16, 48),
                    shade, 0f, Vector2.Zero, 1f, flip, 0f);
        }

        // Второй план: узкая кромка в просветах между естественными стенами и панорамой.
        internal static void DrawWallMoss(int i, int j, SpriteBatch batch)
        {
            float strength = AshenGrottoScene.Strength;
            if (strength <= 0f || j < Main.worldSurface + 12 || !WorldGen.InWorld(i, j, 6)) return;
            Tile t = Main.tile[i, j];
            if (t.HasTile || t.WallColor != 0 || t.IsWallInvisible || t.LiquidAmount > 0) return;
            if (Main.tile[i, j + 1].WallType != 0 || !Open(i, j + 1) || !Open(i, j + 2)) return;
            uint seed = Sample(i, j + 13);
            if (seed % 7 == 0) return;

            var position = new Vector2(i * 16, j * 16 + 18) - Main.screenPosition;
            if (!Main.drawToScreen) position += new Vector2(Main.offScreenRange);
            int frame = (int)(seed % 12);
            if (!Open(i, j + 3) || !Open(i, j + 4)) frame = frame / 4 * 4;
            DrawFringe(batch, position, frame, new Color(65, 92, 111) * strength,
                seed % 2 == 0 ? SpriteEffects.None : SpriteEffects.FlipHorizontally);
        }

        // Атлас 12 × 3, кадр 32 × 96. Второй слой на 304 пикселя ниже — свечение.
        private static void DrawGrowth(int x, int y, int dir, Vector2 pos, SpriteBatch batch,
            Texture2D atlas, Color shade, Color glow, SpriteEffects flip, uint seed, bool moss)
        {
            int room = 1;
            while (room < 7 && Open(x, y + dir * (room + 1))) room++;
            if (room < 3) return;

            int row, frame;
            int variant = (int)((seed >> 5) % 3);
            if (dir > 0)
            {
                row = moss && (seed >> 10) % 10 < 4 ? 1 : 0;
                int level = Math.Min((room - 3) * 3 / 4, (int)((seed >> 13) % 4));
                frame = level * 3 + variant;
                pos.Y += 12;
            }
            else
            {
                int group = !moss ? 0 : (seed >> 9) % 10 < 3 ? 0 : (seed >> 9) % 10 < 7 ? 1 : 2;
                row = 2;
                frame = group * 4 + (int)((seed >> 14) % (room == 3 ? 2 : 4));
                pos.Y -= 92;
            }
            pos.X -= 8;
            var src = new Rectangle(frame * 32, row * 96, 32, 96);

            // Обрезаем только боковые ветки, если сбоку есть блок, предмет или жидкость.
            int reach = dir > 0 ? Math.Min(room, 2 + frame / 3 * 2) : 2;
            for (int k = 1; k <= reach; k++)
            {
                if (Open(x - 1, y + dir * k) && Open(x + 1, y + dir * k)) continue;
                src.X += 8;
                src.Width = 16;
                pos.X += 8;
                break;
            }

            float brightness = Math.Max(.55f, shade.G / 255f);
            Color tint = Color.Lerp(shade, Color.White * (shade.A / 255f), .16f);
            batch.Draw(atlas, pos, src, tint, 0, Vector2.Zero, 1f, flip, 0);
            bool luminous = row == 0 ? variant == 2 : row == 1 ? variant != 0 : frame >= 8 || frame == 3;
            if (!luminous) return;
            src.Y += 304;
            batch.Draw(atlas, pos, src, glow, 0, Vector2.Zero, 1f, flip, 0);
            int tip = row == 2 ? 79 : row == 1 ? VineEnds[frame] : StoneEnds[frame];
            var point = pos + new Vector2(src.Width / 2, tip);
            if (row == 0)
            {
                int dx = frame % 6 == 2 ? 3 : -1;
                point.X += flip == SpriteEffects.None ? dx : -dx;
                DrawDrop(batch, x, y, point, seed, tip, glow);
            }
            AshenGrottoScene.Halo(batch, point, row == 2 ? 58 : 40,
                new Color(46, 147, 115, 0) * (glow.A / 255f * (.64f - brightness * .25f)));
        }

        private static void DrawDrop(SpriteBatch batch, int x, int y, Vector2 point, uint seed, int tip, Color glow)
        {
            // Отсчёт от того же кончика, что и у маски. Останавливаем каплю над препятствием.
            int tick = (int)((Main.GameUpdateCount + seed) % (166u + seed % 107u));
            if (tick >= 30) return;
            int fall = 2 + (int)(.17f * tick * tick);
            int bottom = (12 + tip + fall + 6) / 16;
            if (!WorldGen.InWorld(x, y + bottom, 1)) return;
            for (int k = 1; k <= bottom; k++)
                if (!Open(x, y + k)) return;
            var dest = new Rectangle((int)point.X - 1, (int)point.Y + fall, 2, 2 + tick / 7);
            batch.Draw(TextureAssets.MagicPixel.Value, dest,
                new Color(135, 224, 216, 0) * (glow.A / 255f * (1f - tick / 32f)));
        }

        private static readonly int[] VineEnds = { 20, 24, 26, 34, 38, 40, 50, 52, 54, 70, 78, 86 };
        private static readonly int[] StoneEnds = { 18, 20, 24, 32, 38, 42, 48, 52, 58, 68, 76, 86 };
    }
}

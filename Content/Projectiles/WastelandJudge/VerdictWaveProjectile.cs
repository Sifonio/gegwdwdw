using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Projectiles.WastelandJudge
{
    public class VerdictWaveProjectile : ModProjectile
    {
        public override void SetDefaults()
        {
            Projectile.width = 112;
            Projectile.height = 112;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 75;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
        }

        public override void AI()
        {
            Lighting.AddLight(Projectile.Center, 0.15f, 0.85f, 0.75f);

            if (Main.rand.NextBool(2))
            {
                Dust d = Dust.NewDustDirect(Projectile.BottomLeft, Projectile.width, 10, DustID.DungeonSpirit, -Projectile.velocity.X * 0.2f, -1.8f, 100, Color.Cyan, 1.35f);
                d.noGravity = true;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            SpriteEffects fx = Projectile.velocity.X < 0f ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            float fade = Projectile.timeLeft < 15 ? Projectile.timeLeft / 15f : 1f;
            float scale = 176f / tex.Width;

            Main.EntitySpriteDraw(
                tex,
                Projectile.Bottom + new Vector2(0f, 10f) - Main.screenPosition,
                null,
                Color.White * fade,
                0f,
                new Vector2(tex.Width * 0.5f, tex.Height * 0.82f),
                scale,
                fx,
                0
            );
            return false;
        }
    }
}
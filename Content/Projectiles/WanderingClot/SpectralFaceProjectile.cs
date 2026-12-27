using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Projectiles.WanderingClot
{
    public class SpectralFaceProjectile : ModProjectile
    {
        public override void SetDefaults()
        {
            Projectile.width = 34;
            Projectile.height = 34;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 320;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.alpha = 40;
        }

        public override void AI()
        {
            Projectile.ai[0]++;

            if (Projectile.ai[0] < 25f)
            {
                Player target = Main.player[Player.FindClosest(Projectile.Center, 1, 1)];
                if (target.active && !target.dead)
                {
                    Vector2 toPlayer = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitX);
                    float speed = Projectile.velocity.Length();
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity, toPlayer * speed, 0.06f);
                }
            }
            else if (Projectile.velocity.Length() < 8.9f)
            {
                Projectile.velocity *= 1.015f;
            }

            Projectile.rotation = Projectile.velocity.ToRotation();
            Lighting.AddLight(Projectile.Center, 0.35f, 0.55f, 0.65f);

            if (Main.rand.NextBool(2))
            {
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.SpectreStaff, 0f, 0f, 100, Color.LightCyan, 1.1f);
                d.noGravity = true;
                d.velocity *= 0.3f;
            }
        }
    }
}
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Projectiles.WanderingClot
{
    public class MistPuddleProjectile : ModProjectile
    {
        public override void SetDefaults()
        {
            Projectile.width = 48;
            Projectile.height = 14;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 300; // 5 секунд
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.alpha = 90;
        }

        public override void AI()
        {
            Projectile.velocity = Vector2.Zero;

            // Плавное исчезновение в последнюю секунду
            if (Projectile.timeLeft < 60)
                Projectile.alpha = (int)MathHelper.Lerp(255, 90, Projectile.timeLeft / 60f);

            if (Main.rand.NextBool(3))
            {
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Cloud, 0f, -0.8f, 140, Color.LightSteelBlue, 1.1f);
                d.noGravity = true;
            }
        }
    }
}
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Projectiles.ChoirOfWhispers
{
    public class WhisperScytheProjectile : ModProjectile
    {
        private int BossIndex => (int)Projectile.ai[0];
        private ref float Timer => ref Projectile.ai[1];

        public override void SetDefaults()
        {
            // Хитбокс увеличен в 1.5 раза (56 -> 84) под новый спрайт 90x90
            Projectile.width = 84;
            Projectile.height = 84;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 220;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
        }

        public override void AI()
        {
            Timer++;
            Projectile.rotation += 0.42f;
            Lighting.AddLight(Projectile.Center, 0.65f, 0.2f, 0.9f);

            if (Timer < 38)
            {
                Projectile.velocity *= 0.975f;
            }
            else if (Timer == 38 && Main.expertMode)
            {
                // Скорость разворота в Эксперте увеличена в 1.2 раза (9.5 -> 11.4)
                Player target = Main.player[Player.FindClosest(Projectile.Center, 1, 1)];
                if (target.active && !target.dead)
                {
                    Vector2 toPlayer = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitX);
                    Projectile.velocity = toPlayer * 11.4f;
                }
            }
            else if (Timer > 48)
            {
                // Скорость возврата увеличена в 1.2 раза (14 -> 16.8)
                if (BossIndex >= 0 && BossIndex < Main.maxNPCs && Main.npc[BossIndex].active)
                {
                    Vector2 toBoss = Main.npc[BossIndex].Center - Projectile.Center;
                    if (toBoss.Length() < 55f)
                    {
                        Projectile.Kill();
                        return;
                    }
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity, toBoss.SafeNormalize(Vector2.UnitX) * 16.8f, 0.12f);
                }
            }

            if (Main.rand.NextBool(2))
            {
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.PurpleTorch, 0f, 0f, 80, Color.Violet, 1.4f);
                d.noGravity = true;
            }
        }
    }
}
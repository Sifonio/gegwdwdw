using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Projectiles.WastelandJudge
{
    public class FallingChainProjectile : ModProjectile
    {
        public override string Texture => "gegwdwdw/Content/Projectiles/WastelandJudge/JudgeChain";

        private ref float Timer => ref Projectile.ai[0];

        public override void SetDefaults()
        {
            Projectile.width = 22;
            Projectile.height = 144;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 110;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
        }

        public override void AI()
        {
            Timer++;

            if (Timer < 30)
            {
                Projectile.velocity = Vector2.Zero;
                if (Timer % 5 == 0)
                {
                    Dust d = Dust.NewDustPerfect(Projectile.Center + new Vector2(0, Main.rand.NextFloat(0f, 300f)), DustID.Smoke, Vector2.Zero, 100, Color.LightGray, 1.1f);
                    d.noGravity = true;
                }
            }
            else if (Timer == 30)
            {
                SoundEngine.PlaySound(SoundID.Item1 with { Pitch = -0.3f }, Projectile.Center);
                Projectile.velocity = new Vector2(0f, 22f);
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D tex = ModContent.Request<Texture2D>(Texture).Value;
            Color col = Timer < 30
                ? new Color(180, 185, 195, 140) * 0.6f
                : Color.Lerp(lightColor, new Color(190, 195, 205), 0.35f);

            // 8 звеньев цепи (в 2 раза длиннее)
            float step = tex.Height - 4f;
            for (int i = -3; i <= 4; i++)
            {
                Vector2 pos = Projectile.Center + new Vector2(0f, i * step) - Main.screenPosition;
                Main.EntitySpriteDraw(tex, pos, null, col, 0f, tex.Size() * 0.5f, 1.15f, SpriteEffects.None, 0);
            }
            return false;
        }
    }
}
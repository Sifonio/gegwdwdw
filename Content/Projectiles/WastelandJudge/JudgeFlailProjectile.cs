using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Projectiles.WastelandJudge
{
    public class JudgeFlailProjectile : ModProjectile
    {
        private int BossIndex => (int)Projectile.ai[0];
        private int Mode => (int)Projectile.ai[1]; // 0 = прямой бросок, 1 = круговой вихрь
        private ref float Timer => ref Projectile.localAI[0];

        public override void SetDefaults()
        {
            Projectile.width = 56;
            Projectile.height = 56;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 140;
            Projectile.tileCollide = true;
            Projectile.ignoreWater = true;
        }

        public override void AI()
        {
            if (BossIndex < 0 || BossIndex >= Main.maxNPCs || !Main.npc[BossIndex].active)
            {
                Projectile.Kill();
                return;
            }

            NPC boss = Main.npc[BossIndex];
            Timer++;
            Projectile.rotation += 0.25f;
            Lighting.AddLight(Projectile.Center, 0.2f, 0.7f, 0.55f);

            if (Mode == 0)
            {
                if (Timer > 28)
                {
                    Projectile.tileCollide = false;
                    Vector2 toBoss = boss.Center - Projectile.Center;
                    if (toBoss.Length() < 45f)
                    {
                        Projectile.Kill();
                        return;
                    }
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity, toBoss.SafeNormalize(Vector2.UnitX) * 24f, 0.18f);
                }
            }
            else
            {
                Projectile.tileCollide = false;
                float radius = Timer < 70
                    ? MathHelper.Lerp(65f, 240f, Timer / 70f)
                    : MathHelper.Lerp(240f, 40f, (Timer - 70f) / 25f);

                float angle = Timer * 0.21f;
                Projectile.Center = boss.Center + angle.ToRotationVector2() * radius;

                if (Timer >= 95)
                {
                    Projectile.Kill();
                    return;
                }
            }

            if (Main.rand.NextBool(2))
            {
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.CursedTorch, 0f, 0f, 90, Color.Aquamarine, 1.25f);
                d.noGravity = true;
            }
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            SoundEngine.PlaySound(SoundID.Item70 with { Pitch = -0.3f }, Projectile.Center);
            for (int i = 0; i < 16; i++)
                Dust.NewDust(Projectile.position, Projectile.width, Projectile.height, DustID.Torch, Main.rand.NextFloat(-5f, 5f), Main.rand.NextFloat(-5f, 5f), 0, Color.Orange, 1.5f);

            Timer = Math.Max(Timer, 29);
            Projectile.velocity = -oldVelocity * 0.4f;
            return false;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (BossIndex < 0 || BossIndex >= Main.maxNPCs || !Main.npc[BossIndex].active)
                return false;

            NPC boss = Main.npc[BossIndex];
            Vector2 start = boss.Center + new Vector2(boss.spriteDirection * 24f, 6f);
            Vector2 end = Projectile.Center;
            Vector2 diff = end - start;
            float dist = diff.Length();

            // Защита от деления на ноль (NaN), которое вызывало вылет после вихря
            if (dist > 4f && !float.IsNaN(dist))
            {
                Vector2 unit = diff / dist;
                float rot = diff.ToRotation() - MathHelper.PiOver2;
                Texture2D chainTex = ModContent.Request<Texture2D>("gegwdwdw/Content/Projectiles/WastelandJudge/JudgeChain").Value;
                float step = Math.Max(8f, chainTex.Height - 4f);

                for (float d = 0f; d < dist; d += step)
                {
                    Vector2 pos = start + unit * d;
                    int tx = Math.Clamp((int)(pos.X / 16f), 0, Main.maxTilesX - 1);
                    int ty = Math.Clamp((int)(pos.Y / 16f), 0, Main.maxTilesY - 1);
                    Color col = Lighting.GetColor(tx, ty);
                    Main.EntitySpriteDraw(chainTex, pos - Main.screenPosition, null, col, rot, chainTex.Size() * 0.5f, 1.0f, SpriteEffects.None, 0);
                }
            }

            Texture2D ballTex = TextureAssets.Projectile[Type].Value;
            Main.EntitySpriteDraw(ballTex, Projectile.Center - Main.screenPosition, null, lightColor, Projectile.rotation, ballTex.Size() * 0.5f, 1.05f, SpriteEffects.None, 0);
            return false;
        }
    }
}
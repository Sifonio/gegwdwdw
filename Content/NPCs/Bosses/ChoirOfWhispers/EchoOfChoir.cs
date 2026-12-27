using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using gegwdwdw.Content.Projectiles.ChoirOfWhispers;

namespace gegwdwdw.Content.NPCs.Bosses.ChoirOfWhispers
{
    public class EchoOfChoir : ModNPC
    {
        private int BossIndex => (int)NPC.ai[0];
        private int SlotIndex => (int)NPC.ai[1];
        private ref float ActionTimer => ref NPC.ai[2];

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 4;
        }

        public override void SetDefaults()
        {
            NPC.width = 34;
            NPC.height = 34;
            NPC.damage = 22;
            NPC.defense = 4;
            NPC.lifeMax = 260;
            NPC.HitSound = SoundID.NPCHit54;
            NPC.DeathSound = SoundID.NPCDeath6;
            NPC.knockBackResist = 0.3f;
            NPC.aiStyle = -1;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
        }

        public override void AI()
        {
            if (BossIndex < 0 || BossIndex >= Main.maxNPCs || !Main.npc[BossIndex].active || Main.npc[BossIndex].type != ModContent.NPCType<ChoirOfWhispers>())
            {
                NPC.life = 0;
                NPC.checkDead();
                return;
            }

            NPC boss = Main.npc[BossIndex];
            bool bossPhase2 = boss.life <= boss.lifeMax * 0.5f;

            NPC.TargetClosest(true);
            Player target = Main.player[NPC.target];
            NPC.spriteDirection = target.Center.X >= NPC.Center.X ? 1 : -1;

            ActionTimer++;

            if (!bossPhase2)
            {
                // 1-я фаза: орбита вокруг босса + выстрел сгустками шёпота
                float angle = Main.GameUpdateCount * 0.035f + SlotIndex * MathHelper.TwoPi / 3f;
                Vector2 orbitPos = boss.Center + new Vector2((float)Math.Cos(angle) * 125f, (float)Math.Sin(angle) * 95f);
                NPC.velocity = Vector2.Lerp(NPC.velocity, (orbitPos - NPC.Center) * 0.14f, 0.18f);

                if (ActionTimer >= 130 + SlotIndex * 35)
                {
                    ActionTimer = 0f;
                    if (Main.netMode != NetmodeID.MultiplayerClient && target.active && !target.dead)
                    {
                        Vector2 dir = (target.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
                        Projectile.NewProjectile(
                            NPC.GetSource_FromAI(),
                            NPC.Center,
                            dir * 5.2f,
                            ModContent.ProjectileType<WhisperOrbProjectile>(),
                            16,
                            1f,
                            Main.myPlayer
                        );
                    }
                }
            }
            else
            {
                // 2-я фаза: бешенство свиты — по очереди таранят игрока
                int cycle = (int)(ActionTimer + SlotIndex * 40) % 120;
                if (cycle < 75)
                {
                    float angle = Main.GameUpdateCount * 0.06f + SlotIndex * MathHelper.TwoPi / 3f;
                    Vector2 orbitPos = boss.Center + new Vector2((float)Math.Cos(angle) * 140f, (float)Math.Sin(angle) * 110f);
                    NPC.velocity = Vector2.Lerp(NPC.velocity, (orbitPos - NPC.Center) * 0.15f, 0.15f);
                }
                else if (cycle == 75)
                {
                    Vector2 dash = (target.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
                    NPC.velocity = dash * 10.5f;
                    SoundEngine.PlaySound(SoundID.Item8 with { Volume = 0.5f, Pitch = 0.3f }, NPC.Center);
                }
                else
                {
                    NPC.velocity *= 0.97f;
                }
            }

            if (Main.rand.NextBool(4))
            {
                Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Shadowflame, 0f, 0f, 120, Color.Violet, 0.9f);
                d.noGravity = true;
            }
        }

        public override void OnKill()
        {
            // В Эксперте/Мастере: взрыв кольцом из 4 медленных фиолетовых искр
            if (Main.expertMode && Main.netMode != NetmodeID.MultiplayerClient)
            {
                for (int i = 0; i < 4; i++)
                {
                    Vector2 vel = Vector2.UnitX.RotatedBy(MathHelper.PiOver2 * i + MathHelper.PiOver4) * 4.2f;
                    Projectile.NewProjectile(
                        NPC.GetSource_Death(),
                        NPC.Center,
                        vel,
                        ModContent.ProjectileType<WhisperOrbProjectile>(),
                        16,
                        1f,
                        Main.myPlayer
                    );
                }
            }
        }

        public override void FindFrame(int frameHeight)
        {
            NPC.frameCounter += 0.15;
            if (NPC.frameCounter >= Main.npcFrameCount[Type])
                NPC.frameCounter = 0;

            NPC.frame.Y = (int)NPC.frameCounter * frameHeight;
        }
    }
}
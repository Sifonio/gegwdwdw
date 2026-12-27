using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.ItemDropRules;
using gegwdwdw.Content.Items.Materials;
using Terraria.ID;
using Terraria.ModLoader;
using gegwdwdw.Content.Projectiles.WanderingClot;

namespace gegwdwdw.Content.NPCs.Bosses.WanderingClot
{
    [AutoloadBossHead]
    public class WanderingClot : ModNPC
    {
        private bool IsPhase2 => NPC.life <= NPC.lifeMax * 0.5f;

        private ref float HoverTimer => ref NPC.ai[0];
        private ref float ShootTimer => ref NPC.ai[1];
        private ref float PuddleTimer => ref NPC.ai[2];
        private ref float SpawnTimer => ref NPC.ai[3];

        private bool phase2Triggered = false;

        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<SpiritSlime>(), 1, 20, 27));
        }

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 8; // В 2 раза больше кадров анимации
            NPCID.Sets.MPAllowedEnemies[Type] = true;
            NPCID.Sets.BossBestiaryPriority.Add(Type);
        }

        public override void SetDefaults()
        {
            // Размер увеличен в 1.5 раза (под спрайт 240x210 на кадр)
            NPC.width = 222;
            NPC.height = 192;
            NPC.damage = 32;
            NPC.defense = 8;
            NPC.lifeMax = 1600;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;
            NPC.value = Item.buyPrice(gold: 2);
            NPC.knockBackResist = 0f;
            NPC.aiStyle = -1;
            NPC.boss = true;
            NPC.alpha = 40;

            NPC.noGravity = true;
            NPC.noTileCollide = true;
            Music = MusicID.Boss1;
        }

        public override Color? GetAlpha(Color drawColor)
        {
            Color baseColor = drawColor * ((255 - NPC.alpha) / 255f);

            // На 2-й фазе перекрашиваем спрайт в более зелёный эктоплазменный оттенок
            if (IsPhase2)
            {
                return new Color(
                    (int)(baseColor.R * 0.62f),
                    (int)Math.Min(255, baseColor.G * 1.18f + 24),
                    (int)(baseColor.B * 0.70f),
                    baseColor.A
                );
            }

            return baseColor;
        }

        public override void AI()
        {
            NPC.TargetClosest(true);
            Player target = Main.player[NPC.target];

            if (!target.active || target.dead || Vector2.Distance(NPC.Center, target.Center) > 3500f)
            {
                NPC.velocity.Y -= 0.25f;
                NPC.EncourageDespawn(10);
                return;
            }

            // Переход во 2-ю фазу (зелёная вспышка частиц)
            if (IsPhase2 && !phase2Triggered)
            {
                phase2Triggered = true;
                SoundEngine.PlaySound(SoundID.Roar, NPC.Center);
                for (int i = 0; i < 45; i++)
                {
                    Vector2 speed = Main.rand.NextVector2CircularEdge(7f, 7f);
                    Dust.NewDustPerfect(NPC.Center, DustID.CursedTorch, speed, 100, Color.LightGreen, 1.8f).noGravity = true;
                }
            }

            NPC.spriteDirection = target.Center.X >= NPC.Center.X ? 1 : -1;

            // --- 1. ПЛАВНЫЙ ПОЛЁТ СКВОЗЬ БЛОКИ ---
            HoverTimer++;
            float moveSpeed = IsPhase2 ? 3.2f : 1.85f;
            float inertia = IsPhase2 ? 0.055f : 0.035f;

            Vector2 hoverOffset = new Vector2(0f, -44f + (float)Math.Sin(HoverTimer * 0.05f) * 30f);
            Vector2 toTarget = (target.Center + hoverOffset - NPC.Center).SafeNormalize(Vector2.UnitX);
            NPC.velocity = Vector2.Lerp(NPC.velocity, toTarget * moveSpeed, inertia);
            NPC.rotation = NPC.velocity.X * 0.025f;

            // --- 2. ЛУЖИ ТУМАНА ---
            PuddleTimer++;
            float puddleCooldown = IsPhase2 ? 50f : 80f;
            if (PuddleTimer >= puddleCooldown)
            {
                PuddleTimer = 0f;
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Vector2 puddlePos = FindGroundBelow(NPC.Center + new Vector2(Main.rand.Next(-65, 66), 0f));
                    Projectile.NewProjectile(
                        NPC.GetSource_FromAI(),
                        puddlePos,
                        Vector2.Zero,
                        ModContent.ProjectileType<MistPuddleProjectile>(),
                        14,
                        0f,
                        Main.myPlayer
                    );
                }
            }

            // --- 3. ОСНОВНАЯ АТАКА: ВЫСТРЕЛ БОЛЬШИМ ЛИЦОМ (СКОРОСТЬ -15%) ---
            ShootTimer++;
            float shootCooldown = IsPhase2 ? 95f : 165f;

            if (ShootTimer >= shootCooldown)
            {
                ShootTimer = 0f;
                SoundEngine.PlaySound(SoundID.NPCDeath6, NPC.Center);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Vector2 toPlayer = (target.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
                    float projSpeed = IsPhase2 ? 5.8f : 4.1f; // -15% от 6.8f / 4.8f

                    Projectile.NewProjectile(
                        NPC.GetSource_FromAI(),
                        NPC.Center + toPlayer * 65f,
                        toPlayer * projSpeed,
                        ModContent.ProjectileType<SpectralFaceProjectile>(),
                        18,
                        2f,
                        Main.myPlayer
                    );
                }
            }

            // --- 4. АТАКА 2-Й ФАЗЫ: СПАВН МЕЛКИХ БЫСТРЫХ ДУХОВ ---
            if (IsPhase2)
            {
                SpawnTimer++;
                if (SpawnTimer >= 210f)
                {
                    SpawnTimer = 0f;
                    int spiritType = ModContent.NPCType<WanderingSpirit>();

                    if (NPC.CountNPCS(spiritType) < 4 && Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        for (int i = 0; i < 2; i++)
                        {
                            Vector2 spawnPos = NPC.Center + Main.rand.NextVector2Circular(85f, 65f);
                            NPC.NewNPC(NPC.GetSource_FromAI(), (int)spawnPos.X, (int)spawnPos.Y, spiritType);
                        }
                        SoundEngine.PlaySound(SoundID.Item8, NPC.Center);
                    }
                }
            }

            // Частицы тумана (зеленеют во 2-й фазе)
            if (Main.rand.NextBool(3))
            {
                Color dustColor = IsPhase2 ? Color.MediumSeaGreen : Color.LightSteelBlue;
                Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Cloud, 0f, 0.4f, 150, dustColor, 1.4f);
                d.noGravity = true;
            }
        }

        private static Vector2 FindGroundBelow(Vector2 startPos)
        {
            int tileX = (int)(startPos.X / 16f);
            int startTileY = (int)(startPos.Y / 16f);

            for (int dy = 0; dy < 18; dy++)
            {
                int checkY = startTileY + dy;
                if (!WorldGen.InWorld(tileX, checkY, 5))
                    break;

                Tile t = Main.tile[tileX, checkY];
                if (t.HasTile && Main.tileSolid[t.TileType])
                    return new Vector2(startPos.X, checkY * 16f - 6f);
            }

            return startPos + new Vector2(0f, 75f);
        }

        public override void FindFrame(int frameHeight)
        {
            NPC.frameCounter += IsPhase2 ? 0.24 : 0.16;
            if (NPC.frameCounter >= Main.npcFrameCount[Type])
                NPC.frameCounter = 0;

            NPC.frame.Y = (int)NPC.frameCounter * frameHeight;
        }
    }
}
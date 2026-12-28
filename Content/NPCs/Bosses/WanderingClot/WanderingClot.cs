using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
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
        private const int FrameCount = 16;
        private const int ExpertPhase3Percent = 15;
        private const int MasterPhase3Percent = 25;
        private Asset<Texture2D> aura;
        private bool IsPhase3 => (Main.masterMode || Main.expertMode) &&
            NPC.life * 100L <= NPC.lifeMax * (Main.masterMode ? MasterPhase3Percent : ExpertPhase3Percent);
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
            Main.npcFrameCount[Type] = FrameCount;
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
            NPC.lifeMax = 1200;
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

        // Кадр ауры соответствует позе босса. Оба слоя используют одну точку поворота.
        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            if (!IsPhase3 || Main.dedServ || NPC.frame.Height <= 0)
                return true;

            aura ??= ModContent.Request<Texture2D>(Texture + "_Aura", AssetRequestMode.ImmediateLoad);
            Texture2D glow = aura.Value;
            int index = NPC.frame.Y / NPC.frame.Height;
            int h = glow.Height / FrameCount;
            Rectangle halo = new Rectangle(0, index * h, glow.Width, h);
            Vector2 center = (NPC.Bottom - screenPos).Floor() +
                new Vector2(0f, NPC.gfxOffY + 4f - NPC.frame.Height * NPC.scale * 0.5f);
            SpriteEffects flip = NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            float pulse = 0.90f + 0.10f * (float)Math.Sin(HoverTimer * 0.12f);
            spriteBatch.Draw(glow, center, halo, Color.White * pulse, NPC.rotation,
                halo.Size() * 0.5f, NPC.scale * 2f, flip, 0f);
            Texture2D body = Terraria.GameContent.TextureAssets.Npc[Type].Value;
            spriteBatch.Draw(body, center, NPC.frame, NPC.GetAlpha(drawColor), NPC.rotation,
                NPC.frame.Size() * 0.5f, NPC.scale, flip, 0f);
            return false;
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

            if (IsPhase3 && !Main.dedServ)
                Lighting.AddLight(NPC.Center, 0.22f, 0.80f, 0.50f);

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

            // --- 4. ДОПОЛНИТЕЛЬНАЯ АТАКА: ДВА ДУХА ВО ВТОРОЙ ФАЗЕ, ЧЕТЫРЕ В ТРЕТЬЕЙ ---
            if (IsPhase2)
            {
                SpawnTimer++;
                if (SpawnTimer >= 210f)
                {
                    SpawnTimer = 0f;
                    int spiritType = ModContent.NPCType<WanderingSpirit>();

                    // Два полных призыва в третьей фазе. Во второй сохраняем прежний лимит.
                    int waveSize = IsPhase3 ? 4 : 2;
                    int limit = IsPhase3 ? 8 : 4;
                    if (Main.netMode != NetmodeID.MultiplayerClient && NPC.CountNPCS(spiritType) <= (IsPhase3 ? limit - waveSize : limit - 1))
                    {
                        for (int i = 0; i < waveSize; i++)
                        {
                            // Четыре духа появляются по краям тела и не сливаются в одну точку.
                            Vector2 offset = IsPhase3
                                ? (MathHelper.PiOver4 + i * MathHelper.PiOver2).ToRotationVector2() * new Vector2(85f, 65f)
                                : Main.rand.NextVector2Circular(85f, 65f);
                            Vector2 spawnPos = NPC.Center + offset;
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
            // Удвоенная частота сохраняет длительность цикла при переходе с 8 кадров на 16.
            double rate = IsPhase3 ? 0.56 : IsPhase2 ? 0.48 : 0.32;
            NPC.frameCounter = (NPC.frameCounter + rate) % FrameCount;

            NPC.frame.Y = (int)NPC.frameCounter * frameHeight;
        }
    }
}
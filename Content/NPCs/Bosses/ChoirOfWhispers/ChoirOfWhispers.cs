using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using gegwdwdw.Content.Items.Materials;
using gegwdwdw.Content.Projectiles.ChoirOfWhispers;

namespace gegwdwdw.Content.NPCs.Bosses.ChoirOfWhispers
{
    [AutoloadBossHead]
    public class ChoirOfWhispers : ModNPC
    {
        private bool IsPhase2 => NPC.life <= NPC.lifeMax * 0.5f;

        // Состояния ИИ
        private enum AIState
        {
            Hover = 0,
            ScytheSlash = 1,
            BoomerangThrow = 2,
            PhantomStep = 3,
            Crescendo = 4
        }

        private AIState State
        {
            get => (AIState)(int)NPC.ai[0];
            set => NPC.ai[0] = (float)value;
        }

        private ref float StateTimer => ref NPC.ai[1];
        private ref float AttackCounter => ref NPC.ai[2];
        private ref float SubStep => ref NPC.ai[3];

        private bool minionsSpawned = false;
        private bool phase2Triggered = false;
        private Vector2 dashDirection = Vector2.UnitX;
        private int baseDefense = 12;

        // Поля для анимации взмаха большой косы
        private int swingAnimTimer = 0;
        private float swingBaseAngle = 0f;
        private int swingDir = 1;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 30;
            NPCID.Sets.MPAllowedEnemies[Type] = true;
            NPCID.Sets.BossBestiaryPriority.Add(Type);
            NPCID.Sets.TrailCacheLength[Type] = 7;
            NPCID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetDefaults()
        {
            NPC.width = 140;
            NPC.height = 150;
            NPC.damage = 34;
            NPC.defense = baseDefense;
            NPC.lifeMax = 3400; // Этап Мозга Ктулху / Пожирателя Миров
            NPC.HitSound = SoundID.NPCHit54 with { Pitch = -0.15f, PitchVariance = 0.2f };
            NPC.DeathSound = SoundID.NPCDeath52 with { Pitch = -0.3f };
            NPC.value = Item.buyPrice(gold: 4);
            NPC.knockBackResist = 0f;
            NPC.aiStyle = -1;
            NPC.boss = true;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            Music = MusicID.Boss3;
        }

        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<ShadowCloth>(), 1, 15, 20));
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<ShadowScrap>(), 1));
        }

        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
        {
            NPC.lifeMax = (int)(NPC.lifeMax * 0.72f * balance * bossAdjustment);
            NPC.damage = (int)(NPC.damage * 0.75f);
        }

        public override void AI()
        {
            NPC.TargetClosest(true);
            Player target = Main.player[NPC.target];

            if (!target.active || target.dead || Vector2.Distance(NPC.Center, target.Center) > 3800f)
            {
                NPC.velocity.Y -= 0.3f;
                NPC.EncourageDespawn(10);
                return;
            }

            // Первичный спавн 3 прислужников
            if (!minionsSpawned)
            {
                minionsSpawned = true;
                SpawnEchoes(false);
            }

            // Пересчёт защиты: +10% за каждого живого прислужника
            int aliveEchoes = CountAliveEchoes();
            NPC.defense = (int)(baseDefense * (1f + aliveEchoes * 0.10f));

            // Переход во 2-ю фазу
            if (IsPhase2 && !phase2Triggered)
            {
                phase2Triggered = true;
                SoundEngine.PlaySound(SoundID.Roar with { Pitch = -0.25f }, NPC.Center);

                for (int i = 0; i < 45; i++)
                {
                    Vector2 speed = Main.rand.NextVector2CircularEdge(7f, 7f);
                    Dust.NewDustPerfect(NPC.Center, DustID.Shadowflame, speed, 80, Color.MediumPurple, 1.8f).noGravity = true;
                }

                // Если все прислужники убиты — один раз перепризываем их с 50% HP
                if (aliveEchoes == 0)
                    SpawnEchoes(true);

                SwitchState(AIState.PhantomStep);
            }

            if (swingAnimTimer > 0)
                swingAnimTimer--;

            StateTimer++;

            switch (State)
            {
                case AIState.Hover:
                    DoHover(target);
                    break;
                case AIState.ScytheSlash:
                    DoScytheSlash(target);
                    break;
                case AIState.BoomerangThrow:
                    DoBoomerangThrow(target);
                    break;
                case AIState.PhantomStep:
                    DoPhantomStep(target);
                    break;
                case AIState.Crescendo:
                    DoCrescendo(target);
                    break;
            }

            // Фоновые частицы фиолетового тумана
            if (Main.rand.NextBool(3))
            {
                Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Shadowflame, 0f, -0.5f, 120, Color.Violet, IsPhase2 ? 1.35f : 1.05f);
                d.noGravity = true;
            }
        }

        private void DoHover(Player target)
        {
            NPC.alpha = Math.Max(0, NPC.alpha - 15);
            NPC.spriteDirection = target.Center.X >= NPC.Center.X ? 1 : -1;

            float side = target.Center.X > NPC.Center.X ? -240f : 240f;
            Vector2 desiredPos = target.Center + new Vector2(side, -90f + (float)Math.Sin(StateTimer * 0.06f) * 35f);
            Vector2 toPos = desiredPos - NPC.Center;
            float speed = IsPhase2 ? 11.25f : 7.8f;

            if (toPos.Length() > 20f)
                NPC.velocity = Vector2.Lerp(NPC.velocity, toPos.SafeNormalize(Vector2.Zero) * speed, 0.085f);

            NPC.rotation = MathHelper.Lerp(NPC.rotation, NPC.velocity.X * 0.03f, 0.12f);

            int hoverDuration = IsPhase2 ? 45 : 70;
            if (StateTimer >= hoverDuration)
            {
                AttackCounter++;
                if (!IsPhase2)
                {
                    SwitchState(AttackCounter % 2 == 0 ? AIState.BoomerangThrow : AIState.ScytheSlash);
                }
                else
                {
                    int cycle = (int)AttackCounter % 3;
                    if (cycle == 0) SwitchState(AIState.PhantomStep);
                    else if (cycle == 1) SwitchState(AIState.Crescendo);
                    else SwitchState(AIState.BoomerangThrow);
                }
            }
        }

        // Рассечение косой: замах -> длинный рывок (×2) + фиолетовый серп энергии
        private void DoScytheSlash(Player target)
        {
            if (StateTimer < 26)
            {
                // Фаза замаха
                NPC.spriteDirection = target.Center.X >= NPC.Center.X ? 1 : -1;
                dashDirection = (target.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
                NPC.velocity *= 0.88f;
                NPC.rotation = MathHelper.Lerp(NPC.rotation, -NPC.spriteDirection * 0.35f, 0.18f);

                if (StateTimer % 4 == 0)
                {
                    Dust d = Dust.NewDustPerfect(NPC.Center + dashDirection * 40f, DustID.PurpleTorch, -dashDirection * 2f, 0, Color.Magenta, 1.5f);
                    d.noGravity = true;
                }
            }
            else if (StateTimer == 26)
            {
                // Рывок и взмах большой косой
                SoundEngine.PlaySound(SoundID.Item71 with { Pitch = -0.2f }, NPC.Center);
                NPC.velocity = dashDirection * (IsPhase2 ? 26f : 21f);
                NPC.rotation = NPC.spriteDirection * 0.42f;
                TriggerBigScytheSwing(dashDirection);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Projectile.NewProjectile(
                        NPC.GetSource_FromAI(),
                        NPC.Center + dashDirection * 45f,
                        dashDirection * (IsPhase2 ? 10.5f : 8.5f),
                        ModContent.ProjectileType<ScytheWaveProjectile>(),
                        22,
                        2f,
                        Main.myPlayer
                    );
                }
            }
            else if (StateTimer < 72)
            {
                NPC.velocity *= 0.97f;
                NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.08f);
            }
            else
            {
                SwitchState(AIState.Hover);
            }
        }

        // Бросок косы-бумеранга (скорость полёта ×1.2)
        private void DoBoomerangThrow(Player target)
        {
            NPC.spriteDirection = target.Center.X >= NPC.Center.X ? 1 : -1;
            NPC.velocity *= 0.92f;

            if (StateTimer < 22)
            {
                // Анимация раскрутки
                NPC.rotation = MathHelper.Lerp(NPC.rotation, -NPC.spriteDirection * 0.28f, 0.2f);
            }
            else if (StateTimer == 22)
            {
                SoundEngine.PlaySound(SoundID.Item71 with { Pitch = 0.1f }, NPC.Center);
                NPC.rotation = NPC.spriteDirection * 0.3f;

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Vector2 dir = (target.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
                    Projectile.NewProjectile(
                        NPC.GetSource_FromAI(),
                        NPC.Center,
                        dir * (IsPhase2 ? 16.2f : 13.2f),
                        ModContent.ProjectileType<WhisperScytheProjectile>(),
                        24,
                        2f,
                        Main.myPlayer,
                        ai0: NPC.whoAmI
                    );
                }
            }
            else if (StateTimer < 70)
            {
                NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.1f);
            }
            else
            {
                SwitchState(AIState.Hover);
            }
        }

        // Призрачный шаг. Задержка после телепортации зависит от сложности мира.
        private const int PhantomTeleportTick = 24;
        private static int PhantomWindupTicks => Main.masterMode ? 45 : Main.expertMode ? 60 : 70;
        private static int PhantomDashTick => PhantomTeleportTick + PhantomWindupTicks;
        private static int PhantomEndTick => PhantomDashTick + 46;
        // На последнем из пяти кадров замаха игрок уже может уйти с линии удара.
        private static int PhantomAimLockTick => PhantomDashTick - PhantomWindupTicks / 5;

        // В этом состоянии свободный счётчик SubStep хранит угол для синхронизации с клиентами.
        private ref float PhantomAimAngle => ref NPC.ai[3];

        private void DoPhantomStep(Player target)
        {
            if (StateTimer < PhantomTeleportTick)
            {
                NPC.velocity *= 0.85f;
                NPC.alpha = Math.Min(255, NPC.alpha + 12);
            }
            else if (StateTimer == PhantomTeleportTick)
            {
                // Вспышка дыма в старой точке
                SpawnSmokeBurst(NPC.Center);

                float side = Main.rand.NextBool() ? -220f : 220f;
                NPC.Center = target.Center + new Vector2(side, Main.rand.NextFloat(-140f, -60f));
                NPC.velocity = Vector2.Zero;
                NPC.netUpdate = true;

                SpawnSmokeBurst(NPC.Center);
                SoundEngine.PlaySound(SoundID.Item8 with { Pitch = -0.3f }, NPC.Center);
            }
            else if (StateTimer < PhantomDashTick)
            {
                NPC.alpha = Math.Max(0, NPC.alpha - 10);
                if (StateTimer <= PhantomAimLockTick)
                {
                    PhantomAimAngle = (target.Center - NPC.Center).ToRotation();
                    if (StateTimer == PhantomAimLockTick)
                        NPC.netUpdate = true;
                }
                NPC.spriteDirection = PhantomAimAngle.ToRotationVector2().X >= 0f ? 1 : -1;
                NPC.rotation = -NPC.spriteDirection * 0.35f;
            }
            else if (StateTimer == PhantomDashTick)
            {
                dashDirection = PhantomAimAngle.ToRotationVector2();
                NPC.netUpdate = true;
                SoundEngine.PlaySound(SoundID.Item71 with { Pitch = -0.1f }, NPC.Center);
                NPC.velocity = dashDirection * 27f;
                NPC.rotation = NPC.spriteDirection * 0.45f;
                TriggerBigScytheSwing(dashDirection);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Projectile.NewProjectile(
                        NPC.GetSource_FromAI(),
                        NPC.Center + dashDirection * 40f,
                        dashDirection * 11f,
                        ModContent.ProjectileType<ScytheWaveProjectile>(),
                        24,
                        2f,
                        Main.myPlayer
                    );
                }
            }
            else if (StateTimer < PhantomEndTick)
            {
                NPC.velocity *= 0.97f;
                NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.08f);
            }
            else
            {
                SwitchState(AIState.Hover);
            }
        }

        // 2-я фаза: Крещендо Хора (3 быстрых взмаха подряд с веером лезвий)
        private void DoCrescendo(Player target)
        {
            NPC.spriteDirection = target.Center.X >= NPC.Center.X ? 1 : -1;
            NPC.velocity *= 0.9f;

            int swingInterval = 24;
            if (StateTimer % swingInterval == 12 && SubStep < 3)
            {
                SubStep++;
                Vector2 dir = (target.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
                NPC.velocity = dir * 12.75f;
                NPC.rotation = (SubStep % 2 == 0 ? 1 : -1) * 0.4f;
                SoundEngine.PlaySound(SoundID.Item71 with { Pitch = 0.05f * SubStep }, NPC.Center);
                TriggerBigScytheSwing(dir);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    int count = 3;
                    float spread = MathHelper.ToRadians(26f);
                    for (int i = 0; i < count; i++)
                    {
                        float angle = MathHelper.Lerp(-spread, spread, i / (float)(count - 1));
                        Vector2 vel = dir.RotatedBy(angle) * 9.5f;
                        Projectile.NewProjectile(
                            NPC.GetSource_FromAI(),
                            NPC.Center + dir * 35f,
                            vel,
                            ModContent.ProjectileType<ScytheWaveProjectile>(),
                            22,
                            2f,
                            Main.myPlayer
                        );
                    }
                }
            }
            else
            {
                NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.12f);
            }

            if (StateTimer >= swingInterval * 3 + 20)
                SwitchState(AIState.Hover);
        }

        private void SwitchState(AIState next)
        {
            State = next;
            StateTimer = 0f;
            SubStep = 0f;
            NPC.netUpdate = true;
        }

        private void SpawnEchoes(bool halfHealth)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            int echoType = ModContent.NPCType<EchoOfChoir>();
            for (int i = 0; i < 3; i++)
            {
                int idx = NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y, echoType, ai0: NPC.whoAmI, ai1: i);
                if (idx >= 0 && idx < Main.maxNPCs && halfHealth)
                {
                    Main.npc[idx].life = Main.npc[idx].lifeMax / 2;
                    Main.npc[idx].netUpdate = true;
                }
            }
        }

        private int CountAliveEchoes()
        {
            int count = 0;
            int echoType = ModContent.NPCType<EchoOfChoir>();
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n.active && n.type == echoType && (int)n.ai[0] == NPC.whoAmI)
                    count++;
            }
            return count;
        }

        private static void SpawnSmokeBurst(Vector2 pos)
        {
            for (int i = 0; i < 24; i++)
            {
                Vector2 vel = Main.rand.NextVector2Circular(5f, 5f);
                Dust.NewDustPerfect(pos, DustID.Shadowflame, vel, 100, Color.Purple, 1.7f).noGravity = true;
            }
        }

        private void TriggerBigScytheSwing(Vector2 direction)
        {
            swingAnimTimer = 14;
            swingBaseAngle = direction.ToRotation();
            swingDir = direction.X >= 0f ? 1 : -1;

            // Дуга искр вдоль взмаха большой косы
            for (int i = -4; i <= 4; i++)
            {
                float angle = swingBaseAngle + i * 0.22f;
                Vector2 pos = NPC.Center + angle.ToRotationVector2() * 95f;
                Dust d = Dust.NewDustPerfect(pos, DustID.Shadowflame, angle.ToRotationVector2() * 3.5f, 60, Color.Magenta, 1.7f);
                d.noGravity = true;
            }
        }

        public override void FindFrame(int frameHeight)
        {
            // Кадры 25–29: активный удар косой (5 кадров)
            if (swingAnimTimer > 0)
            {
                float strikeProgress = 1f - (swingAnimTimer / 14f);
                int strikeFrame = 25 + Math.Clamp((int)(strikeProgress * 5f), 0, 4);
                NPC.frame.Y = strikeFrame * frameHeight;
                return;
            }

            // Кадры 20–24: замах косой перед ударом или броском (5 кадров)
            float windupProgress = -1f;
            if (State == AIState.ScytheSlash && StateTimer < 26)
                windupProgress = StateTimer / 26f;
            else if (State == AIState.PhantomStep && StateTimer >= PhantomTeleportTick && StateTimer < PhantomDashTick)
                windupProgress = (StateTimer - PhantomTeleportTick) / PhantomWindupTicks;
            else if (State == AIState.BoomerangThrow && StateTimer < 22)
                windupProgress = StateTimer / 22f;

            if (windupProgress >= 0f)
            {
                int windFrame = 20 + Math.Clamp((int)(windupProgress * 5f), 0, 4);
                NPC.frame.Y = windFrame * frameHeight;
                return;
            }

            // Кадры 0–19: плавное парение (20 кадров)
            NPC.frameCounter += IsPhase2 ? 0.60 : 0.40;
            if (NPC.frameCounter >= 20)
                NPC.frameCounter = 0;

            NPC.frame.Y = (int)NPC.frameCounter * frameHeight;
        }

        public override Color? GetAlpha(Color drawColor)
        {
            Color col = drawColor * ((255 - NPC.alpha) / 255f);
            if (IsPhase2)
            {
                // Пурпурное свечение во 2-й фазе
                return new Color(
                    Math.Min(255, col.R + 45),
                    (int)(col.G * 0.8f),
                    Math.Min(255, col.B + 55),
                    col.A
                );
            }
            return col;
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            // Послеобразы (шлейф) при рывках и во 2-й фазе
            if (IsPhase2 || State == AIState.ScytheSlash || State == AIState.PhantomStep)
            {
                Texture2D texture = TextureAssets.Npc[Type].Value;
                Vector2 origin = NPC.frame.Size() * 0.5f;
                SpriteEffects effects = NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

                for (int i = 0; i < NPC.oldPos.Length; i++)
                {
                    Vector2 drawPos = NPC.oldPos[i] + NPC.Size * 0.5f - screenPos;
                    float progress = (NPC.oldPos.Length - i) / (float)NPC.oldPos.Length;
                    Color trailColor = new Color(170, 75, 255, 0) * (progress * 0.45f) * ((255 - NPC.alpha) / 255f);
                    spriteBatch.Draw(texture, drawPos, NPC.frame, trailColor, NPC.rotation, origin, NPC.scale, effects, 0f);
                }
            }
            return true;
        }

        public override void PostDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            // Анимация рассечения большой косой (отключена в 3-й серии атак Crescendo)
            if (swingAnimTimer > 0 && State != AIState.Crescendo)
            {
                float progress = 1f - (swingAnimTimer / 14f);
                float sweepAngle = swingBaseAngle + MathHelper.Lerp(-1.35f * swingDir, 1.35f * swingDir, progress);
                Vector2 slashPos = NPC.Center + sweepAngle.ToRotationVector2() * 78f - screenPos;

                Texture2D slashTex = TextureAssets.Projectile[ModContent.ProjectileType<ScytheWaveProjectile>()].Value;
                Vector2 origin = slashTex.Size() * 0.5f;
                float alpha = (1f - progress) * 0.9f;
                float scale = MathHelper.Lerp(2.1f, 2.9f, progress);

                // Внешнее фиолетовое свечение
                spriteBatch.Draw(
                    slashTex,
                    slashPos,
                    null,
                    new Color(185, 65, 255, 0) * alpha,
                    sweepAngle,
                    origin,
                    scale * 1.15f,
                    SpriteEffects.None,
                    0f
                );

                // Яркое белое ядро взмаха
                spriteBatch.Draw(
                    slashTex,
                    slashPos,
                    null,
                    new Color(255, 235, 255, 0) * (alpha * 0.8f),
                    sweepAngle,
                    origin,
                    scale * 0.85f,
                    SpriteEffects.None,
                    0f
                );
            }
        }
    }
}
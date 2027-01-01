using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using gegwdwdw.Content.Projectiles.WastelandJudge;

namespace gegwdwdw.Content.NPCs.Bosses.WastelandJudge
{
    [AutoloadBossHead]
    public class WastelandJudge : ModNPC
    {
        private bool IsPhase2 => NPC.life <= NPC.lifeMax * 0.5f;

        // Ускорение на низком HP: от 40% до 10% здоровья скорость и темп растут до +50%
        private float RageMultiplier
        {
            get
            {
                float hpRatio = NPC.life / (float)NPC.lifeMax;
                if (hpRatio >= 0.4f) return 1f;
                float t = Math.Clamp((0.4f - hpRatio) / 0.3f, 0f, 1f);
                return 1f + 0.5f * t;
            }
        }

        private enum AIState
        {
            Walk = 0,
            BallSlam = 1,
            Whirlwind = 2,
            ShackleCast = 3,
            VerdictSlam = 4 // 2-я фаза
        }

        private AIState State
        {
            get => (AIState)(int)NPC.ai[0];
            set => NPC.ai[0] = (float)value;
        }

        private ref float StateTimer => ref NPC.ai[1];
        private ref float AttackCounter => ref NPC.ai[2];
        private ref float SubStep => ref NPC.ai[3];

        private bool phase2Triggered = false;
        private float walkCycle = 0f;
        private float animTilt = 0f;
        private Vector2 animScale = Vector2.One;
        private Vector2 animOffset = Vector2.Zero;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 13;
            NPCID.Sets.MPAllowedEnemies[Type] = true;
            NPCID.Sets.BossBestiaryPriority.Add(Type);
            NPCID.Sets.TrailCacheLength[Type] = 6;
            NPCID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetDefaults()
        {
            NPC.width = 130;
            NPC.height = 150;
            NPC.damage = 48;
            NPC.defense = 22;
            NPC.lifeMax = 14000;
            NPC.HitSound = SoundID.NPCHit4 with { Pitch = -0.35f };
            NPC.DeathSound = SoundID.NPCDeath52 with { Pitch = -0.45f };
            NPC.value = Item.buyPrice(gold: 12);
            NPC.knockBackResist = 0f;
            NPC.aiStyle = -1;
            NPC.boss = true;
            NPC.noGravity = false;
            NPC.noTileCollide = false;
            Music = MusicID.Boss2;
        }

        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
        {
            NPC.lifeMax = (int)(NPC.lifeMax * 0.75f * balance * bossAdjustment);
            NPC.damage = (int)(NPC.damage * 0.8f);
        }

        public override void AI()
        {
            NPC.TargetClosest(true);
            Player target = Main.player[NPC.target];

            if (!target.active || target.dead || Vector2.Distance(NPC.Center, target.Center) > 3600f)
            {
                NPC.EncourageDespawn(15);
                return;
            }

            // Переход во 2-ю фазу — «Погребальный звон»
            if (IsPhase2 && !phase2Triggered)
            {
                phase2Triggered = true;
                SoundEngine.PlaySound(SoundID.Item35 with { Pitch = -0.7f, Volume = 1.3f }, NPC.Center);
                SoundEngine.PlaySound(SoundID.Roar with { Pitch = -0.35f }, NPC.Center);

                for (int i = 0; i < 50; i++)
                {
                    Vector2 vel = Main.rand.NextVector2CircularEdge(8f, 8f);
                    int dustType = i % 2 == 0 ? DustID.DungeonSpirit : DustID.Shadowflame;
                    Dust.NewDustPerfect(NPC.Center, dustType, vel, 80, Color.MediumAquamarine, 1.8f).noGravity = true;
                }

                SwitchState(AIState.VerdictSlam);
            }

            // Плавный возврат процедурных трансформаций
            animScale = Vector2.Lerp(animScale, Vector2.One, 0.14f);
            animOffset = Vector2.Lerp(animOffset, Vector2.Zero, 0.18f);

            StateTimer += RageMultiplier;

            switch (State)
            {
                case AIState.Walk:
                    DoWalk(target);
                    break;
                case AIState.BallSlam:
                    DoBallSlam(target);
                    break;
                case AIState.Whirlwind:
                    DoWhirlwind(target);
                    break;
                case AIState.ShackleCast:
                    DoShackleCast(target);
                    break;
                case AIState.VerdictSlam:
                    DoVerdictSlam(target);
                    break;
            }

            // Призрачное свечение от шрамов
            Lighting.AddLight(NPC.Center, 0.25f, 0.75f, 0.65f);
            if (Main.rand.NextBool(4))
            {
                Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.DungeonSpirit, 0f, -1f, 120, Color.Aquamarine, IsPhase2 ? 1.2f : 0.9f);
                d.noGravity = true;
            }
        }

        // Медленная, неотвратимая поступь с анимацией шагов
        private void DoWalk(Player target)
        {
            NPC.noTileCollide = false;
            NPC.noGravity = false;

            float dir = target.Center.X >= NPC.Center.X ? 1f : -1f;
            NPC.spriteDirection = (int)dir;

            float moveSpeed = (IsPhase2 ? 3.4f : 2.3f) * RageMultiplier;
            NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, dir * moveSpeed, 0.08f);

            // Перешагивание невысоких уступов арены
            if (NPC.collideX && NPC.velocity.Y == 0f)
                NPC.velocity.Y = -7.5f;

            // Анимация тяжёлой ходьбы (покачивание + топот)
            if (Math.Abs(NPC.velocity.X) > 0.4f && Math.Abs(NPC.velocity.Y) < 0.2f)
            {
                float prevSin = (float)Math.Sin(walkCycle);
                walkCycle += Math.Abs(NPC.velocity.X) * 0.075f;
                float curSin = (float)Math.Sin(walkCycle);

                animOffset.Y = -Math.Abs(curSin) * 10f;
                animTilt = (float)Math.Cos(walkCycle) * 0.065f * dir;

                // Момент удара сапога о пол
                if (prevSin > 0f && curSin <= 0f)
                {
                    animScale = new Vector2(1.06f, 0.94f);
                    SoundEngine.PlaySound(SoundID.Item70 with { Pitch = -0.6f, Volume = 0.45f }, NPC.Bottom);
                    for (int i = 0; i < 6; i++)
                        Dust.NewDust(NPC.BottomLeft, NPC.width, 6, DustID.Smoke, Main.rand.NextFloat(-2f, 2f), -1.5f, 100, default, 1.3f);
                }
            }
            else
            {
                animTilt = MathHelper.Lerp(animTilt, 0f, 0.1f);
            }

            int walkDuration = IsPhase2 ? 85 : 115;
            if (StateTimer >= walkDuration)
            {
                AttackCounter++;
                if (!IsPhase2)
                {
                    int step = (int)AttackCounter % 3;
                    if (step == 0) SwitchState(AIState.BallSlam);
                    else if (step == 1) SwitchState(AIState.Whirlwind);
                    else SwitchState(AIState.ShackleCast);
                }
                else
                {
                    int step = (int)AttackCounter % 4;
                    if (step == 0) SwitchState(AIState.VerdictSlam);
                    else if (step == 1) SwitchState(AIState.BallSlam);
                    else if (step == 2) SwitchState(AIState.Whirlwind);
                    else SwitchState(AIState.ShackleCast);
                }
            }
        }

        // Основная атака: замах и мощный бросок шара на цепи по прямой
        private void DoBallSlam(Player target)
        {
            NPC.velocity.X *= 0.85f;
            float dir = target.Center.X >= NPC.Center.X ? 1f : -1f;

            if (StateTimer < 28)
            {
                NPC.spriteDirection = (int)dir;
                animTilt = MathHelper.Lerp(animTilt, -dir * 0.28f, 0.15f);
                animOffset.X = MathHelper.Lerp(animOffset.X, -dir * 14f, 0.15f);
                animScale = new Vector2(0.95f, 1.06f);
            }
            else if (SubStep == 0)
            {
                SubStep = 1;
                animTilt = dir * 0.25f;
                animOffset.X = dir * 20f;
                animScale = new Vector2(1.12f, 0.90f);

                SoundEngine.PlaySound(SoundID.Item1 with { Pitch = -0.45f, Volume = 1.2f }, NPC.Center);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Vector2 aim = (target.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
                    Projectile.NewProjectile(
                        NPC.GetSource_FromAI(),
                        NPC.Center + new Vector2(dir * 30f, 10f),
                        aim * (19f * RageMultiplier),
                        ModContent.ProjectileType<JudgeFlailProjectile>(),
                        36,
                        4f,
                        Main.myPlayer,
                        ai0: NPC.whoAmI,
                        ai1: 0f
                    );
                }
            }
            else if (StateTimer >= 88)
            {
                animTilt = 0f;
                SwitchState(AIState.Walk);
            }
            else
            {
                animTilt = MathHelper.Lerp(animTilt, 0f, 0.08f);
            }
        }

        // Круговой удар: босс стоит на месте и раскручивает шар вокруг себя
        private void DoWhirlwind(Player target)
        {
            NPC.velocity.X = 0f;

            if (StateTimer < 20)
            {
                NPC.spriteDirection = target.Center.X >= NPC.Center.X ? 1 : -1;
                animTilt = MathHelper.Lerp(animTilt, -NPC.spriteDirection * 0.15f, 0.15f);
            }
            else if (SubStep == 0)
            {
                SubStep = 1;
                SoundEngine.PlaySound(SoundID.DD2_MonkStaffSwing with { Pitch = -0.35f }, NPC.Center);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Projectile.NewProjectile(
                        NPC.GetSource_FromAI(),
                        NPC.Center,
                        Vector2.Zero,
                        ModContent.ProjectileType<JudgeFlailProjectile>(),
                        34,
                        5f,
                        Main.myPlayer,
                        ai0: NPC.whoAmI,
                        ai1: 1f
                    );
                }
            }
            else if (StateTimer < 115)
            {
                animTilt = (float)Math.Sin(StateTimer * 0.22f) * 0.06f;
            }
            else
            {
                animTilt = 0f;
                SwitchState(AIState.Walk);
            }
        }

        // Призыв призрачных «оков»
        private void DoShackleCast(Player target)
        {
            NPC.velocity.X *= 0.85f;
            NPC.spriteDirection = target.Center.X >= NPC.Center.X ? 1 : -1;

            if (StateTimer < 22)
            {
                animScale = new Vector2(0.94f, 1.08f);
                animTilt = MathHelper.Lerp(animTilt, -NPC.spriteDirection * 0.15f, 0.15f);
            }
            else if (SubStep == 0)
            {
                SubStep = 1;
                SoundEngine.PlaySound(SoundID.Item8 with { Pitch = -0.25f }, NPC.Center);
                animScale = new Vector2(1.1f, 0.92f);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    int count = IsPhase2 ? 3 : 2;
                    for (int i = 0; i < count; i++)
                    {
                        float spread = MathHelper.Lerp(-0.35f, 0.35f, count == 1 ? 0.5f : i / (float)(count - 1));
                        Vector2 dir = (target.Center - NPC.Center).SafeNormalize(Vector2.UnitX).RotatedBy(spread);
                        Projectile.NewProjectile(
                            NPC.GetSource_FromAI(),
                            NPC.Center + new Vector2(0, -30f),
                            dir * (10.5f * RageMultiplier),
                            ModContent.ProjectileType<WastelandShackleProjectile>(),
                            26,
                            1f,
                            Main.myPlayer
                        );
                    }
                }
            }
            else if (StateTimer >= 55)
            {
                SwitchState(AIState.Walk);
            }
        }

        // 2-я фаза: «Приговор» — прыжок вверх, зависание, падение + ударные волны + падающие цепи
        private void DoVerdictSlam(Player target)
        {
            if (SubStep == 0)
            {
                SubStep = 1;
                NPC.noTileCollide = true;
                NPC.noGravity = true;
                SoundEngine.PlaySound(SoundID.Item35 with { Pitch = -0.55f }, NPC.Center);
                animScale = new Vector2(0.82f, 1.25f);

                for (int i = 0; i < 14; i++)
                    Dust.NewDust(NPC.BottomLeft, NPC.width, 8, DustID.DungeonSpirit, Main.rand.NextFloat(-5f, 5f), Main.rand.NextFloat(-3f, 0f), 80, Color.Aquamarine, 1.3f);
            }

            if (StateTimer < 32)
            {
                Vector2 hoverPos = target.Center + new Vector2(0f, -260f);
                NPC.velocity = Vector2.Lerp(NPC.velocity, (hoverPos - NPC.Center) * 0.14f, 0.2f);
                NPC.spriteDirection = target.Center.X >= NPC.Center.X ? 1 : -1;
                animTilt = MathHelper.Lerp(animTilt, -NPC.spriteDirection * 0.12f, 0.15f);
            }
            else if (StateTimer < 50)
            {
                NPC.velocity *= 0.8f;
                animOffset.X = Main.rand.NextFloat(-4f, 4f);
                animScale = new Vector2(0.90f, 1.14f);
            }
            else if (SubStep == 1)
            {
                SubStep = 2;
                NPC.noTileCollide = false;
                NPC.noGravity = false;
                NPC.velocity = new Vector2(0f, 24f);
                animScale = new Vector2(0.86f, 1.20f);
                SoundEngine.PlaySound(SoundID.Item1 with { Pitch = -0.6f }, NPC.Center);
            }
            else if (SubStep == 2)
            {
                NPC.velocity.Y = Math.Max(NPC.velocity.Y, 22f);
                animTilt = MathHelper.Lerp(animTilt, NPC.spriteDirection * 0.16f, 0.2f);

                if (NPC.collideY || StateTimer > 95)
                {
                    SubStep = 3;
                    NPC.velocity = Vector2.Zero;
                    animScale = new Vector2(1.28f, 0.76f);
                    animTilt = 0f;
                    SoundEngine.PlaySound(SoundID.DD2_OgreGroundPound, NPC.Bottom);

                    if (Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        for (int dir = -1; dir <= 1; dir += 2)
                        {
                            Projectile.NewProjectile(
                                NPC.GetSource_FromAI(),
                                NPC.Bottom + new Vector2(dir * 30f, -24f),
                                new Vector2(dir * 11f, 0f),
                                ModContent.ProjectileType<VerdictWaveProjectile>(),
                                32,
                                3f,
                                Main.myPlayer
                            );
                        }

                        for (int i = 0; i < 4; i++)
                        {
                            float offsetX = MathHelper.Lerp(-260f, 260f, i / 3f) + Main.rand.NextFloat(-30f, 30f);
                            Vector2 spawnPos = new Vector2(target.Center.X + offsetX, target.Center.Y - 360f);
                            Projectile.NewProjectile(
                                NPC.GetSource_FromAI(),
                                spawnPos,
                                Vector2.Zero,
                                ModContent.ProjectileType<FallingChainProjectile>(),
                                30,
                                2f,
                                Main.myPlayer
                            );
                        }
                    }

                    for (int i = 0; i < 20; i++)
                        Dust.NewDust(NPC.BottomLeft, NPC.width, 10, DustID.DungeonSpirit, Main.rand.NextFloat(-7f, 7f), Main.rand.NextFloat(-5f, -1f), 60, Color.Aquamarine, 1.5f);
                }
            }
            else if (StateTimer >= 120)
            {
                SwitchState(AIState.Walk);
            }
        }

        private void SwitchState(AIState next)
        {
            State = next;
            StateTimer = 0f;
            SubStep = 0f;
            NPC.netUpdate = true;
        }

        public override void FindFrame(int frameHeight)
        {
            // 1. Если шар в полёте — Кадр 6 (босс без шара)
            int flailType = ModContent.ProjectileType<JudgeFlailProjectile>();
            for (int i = 0; i < Main.maxProjectiles; i++)
            {
                Projectile p = Main.projectile[i];
                if (p.active && p.type == flailType && (int)p.ai[0] == NPC.whoAmI)
                {
                    NPC.frame.Y = 6 * frameHeight;
                    return;
                }
            }

            // 2. Прыжок во 2-й фазе («Приговор»): 11 (взлёт) -> 12 (падение) -> 10 (удар о землю)
            if (State == AIState.VerdictSlam)
            {
                int jumpFrame = SubStep <= 1 ? 11 : (SubStep == 2 ? 12 : 10);
                NPC.frame.Y = jumpFrame * frameHeight;
                return;
            }

            // 3. Замах булавой перед броском или вихрем (Кадры 7–9)
            if ((State == AIState.BallSlam && StateTimer < 28) || (State == AIState.Whirlwind && StateTimer < 20))
            {
                float progress = State == AIState.BallSlam ? StateTimer / 28f : StateTimer / 20f;
                int frame = 7 + Math.Clamp((int)(progress * 3f), 0, 2);
                NPC.frame.Y = frame * frameHeight;
                return;
            }

            // 4. Ходьба (6 кадров: 0–5)
            if (State == AIState.Walk && Math.Abs(NPC.velocity.X) > 0.35f)
            {
                NPC.frameCounter += Math.Abs(NPC.velocity.X) * 0.09;
                if (NPC.frameCounter >= 6)
                    NPC.frameCounter = 0;

                NPC.frame.Y = (int)NPC.frameCounter * frameHeight;
                return;
            }

            NPC.frame.Y = 0;
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Texture2D tex = TextureAssets.Npc[Type].Value;
            // Точка опоры ровно по подошве сапог (y = 354 из 360 -> 0.983f)
            Vector2 origin = new Vector2(NPC.frame.Width * 0.5f, NPC.frame.Height * 0.983f);
            SpriteEffects effects = NPC.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

            Vector2 drawScale = animScale * 0.52f * NPC.scale;
            Vector2 drawPos = NPC.Bottom + animOffset - screenPos;

            if (IsPhase2 || State == AIState.VerdictSlam || State == AIState.Whirlwind)
            {
                for (int i = 0; i < NPC.oldPos.Length; i++)
                {
                    Vector2 trailPos = NPC.oldPos[i] + new Vector2(NPC.width * 0.5f, NPC.height) + animOffset - screenPos;
                    float progress = (NPC.oldPos.Length - i) / (float)NPC.oldPos.Length;
                    Color trailCol = new Color(75, 220, 185, 0) * (progress * 0.35f);
                    spriteBatch.Draw(tex, trailPos, NPC.frame, trailCol, animTilt, origin, drawScale, effects, 0f);
                }
            }

            Color finalColor = IsPhase2
                ? Color.Lerp(drawColor, new Color(180, 255, 235), 0.25f)
                : drawColor;

            spriteBatch.Draw(tex, drawPos, NPC.frame, finalColor, animTilt, origin, drawScale, effects, 0f);
            return false;
        }
    }
}
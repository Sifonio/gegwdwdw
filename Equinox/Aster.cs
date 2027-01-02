using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;
using static gegwdwdw.Equinox.Pattern;

namespace gegwdwdw.Equinox;

[AutoloadBossHead]
public sealed partial class Aster : ModNPC
{
    // ai[0..3] синхронизируются самой игрой. Выбор новой атаки и цели делает сервер.
    internal int Phase => (int)NPC.ai[0];
    internal Move Act => (Move)(int)NPC.ai[1];
    internal int Tick => (int)NPC.ai[2];
    private int Step => (int)NPC.ai[3];
    internal int Side => (Step & 1) == 0 ? 1 : -1;
    internal Vector2 Direction { get; private set; } = Vector2.UnitY;
    private int flank = 1;
    internal int Flank => flank;
    internal float WeaponAngle { get; private set; }
    private Move previousPose;
    private bool FirstSun => Phase == 2 && Eye != null &&
        (Act == Move.Arrival || (Act == Move.Sun && Step == 1 && Tick < SunOff));
    internal EclipseArena Arena { get; private set; }
    internal bool ArenaActive => NPC.active && Act == Move.Requiem && Tick < RequiemTicks && Arena != null;
    private int companion = -1;
    internal int PracticePhase { get; set; }
    private bool Practice => PracticePhase > 0;
    internal bool Protected => Phase >= 3 && Act != Move.Requiem && Eye != null && Act != Move.Ascend && Act != Move.Exit;
    private static bool Host => Main.netMode != NetmodeID.MultiplayerClient;
    internal bool TwinBlades => Phase == 3 || Act == Move.Ascend;
    internal bool Exposed => Phase == 2 && Act == Move.Rite && Tick >= Open && Tick < Close;
    internal bool Grounding => Act == Move.Sun && Tick >= SunOn && Tick < SunOff && Eye != null;
    internal bool Dashing => Act == Move.Ram && Tick >= Launch && Tick < Brake;
    internal NPC Eye
    {
        get
        {
            if ((uint)companion >= Main.maxNPCs) return null;
            NPC e = Main.npc[companion];
            return e.active && e.ModNPC is Witness && (int)e.ai[0] == NPC.whoAmI ? e : null;
        }
    }

    public override string Texture => $"{Mod.Name}/Equinox/Art/Aster";
    public override void SetStaticDefaults()
    {
        NPCID.Sets.MPAllowedEnemies[Type] = true;
        NPCID.Sets.BossBestiaryPriority.Add(Type);
    }

    public override void SetDefaults()
    {
        NPC.width = 124;
        NPC.height = 210;
        NPC.lifeMax = Health;
        NPC.defense = 46;
        NPC.damage = 112;
        NPC.boss = true;
        NPC.noGravity = NPC.noTileCollide = true;
        NPC.knockBackResist = 0f;
        NPC.lavaImmune = true;
        NPC.aiStyle = -1;
        NPC.npcSlots = 12f;
        NPC.value = 0f; // У Астера нет денежной награды.
        NPC.HitSound = SoundID.NPCHit4 with { Volume = .29f, Pitch = -.42f, MaxInstances = 2 };
        NPC.DeathSound = SoundID.NPCDeath14 with { Volume = .72f, Pitch = -.28f };
        if (!Main.dedServ) Music = MusicID.Boss5;
    }

    public override void SetBestiary(BestiaryDatabase db, BestiaryEntry entry) =>
        entry.Info.Add(new FlavorTextBestiaryInfoElement($"Mods.{Mod.Name}.Equinox.AsterLore"));

    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
    {
        NPC.lifeMax = (int)(NPC.lifeMax * .73f * balance * bossAdjustment);
        NPC.damage = (int)(NPC.damage * .77f);
    }

    // Сохраняем сторону захода и направление рывка. После предупреждения
    // ни лазер, ни таран не довернут за уклоняющимся игроком.
    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write((short)companion);
        w.Write(Direction.X); w.Write(Direction.Y);
        w.Write((sbyte)flank);
        w.Write(ArenaActive);
        if (ArenaActive) Arena.Write(w);
    }
    public override void ReceiveExtraAI(BinaryReader r)
    {
        companion = r.ReadInt16();
        Direction = new Vector2(r.ReadSingle(), r.ReadSingle());
        flank = r.ReadSByte();
        if (r.ReadBoolean())
        {
            Arena ??= new EclipseArena(Vector2.Zero);
            Arena.Read(r);
        }
        else Arena = null;
    }

    // Сильный одиночный удар не должен перескочить через появление Сущего или поглощение луны.
    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        // Если сохранить Сущего, он поддерживает защиту Астера до конца боя.
        if (Protected) modifiers.FinalDamage *= .82f;
        int floor = Phase == 4 ? 1 : Floor(Math.Max(1, Phase), NPC.lifeMax);
        if (floor > 0) modifiers.SetMaxDamage(Math.Max(1, NPC.life - floor));
    }
    private bool completing;
    public override bool CheckDead()
    {
        if (Phase == 4 && Act != Move.Ascend && Act != Move.Exit)
        {
            // Отдельная страховка от прямого снятия здоровья и периодического урона.
            if (completing && Host && Act == Move.Requiem && Tick >= RequiemTicks) return true;
            NPC.life = 1;
            NPC.dontTakeDamage = true;
            if (Host && Act != Move.Requiem) StartRequiem();
            return false;
        }
        NPC.life = Math.Max(1, Phase == 4 ? Floor(3, NPC.lifeMax) : Floor(Math.Max(1, Phase), NPC.lifeMax));
        return false;
    }

    // Контакт опасен только в явно отмеченном рывке. Полёт сквозь тело безопасен.
    public override bool CanHitPlayer(Player target, ref int cooldownSlot)
    {
        cooldownSlot = ImmunityCooldownID.Bosses;
        return Dashing;
    }
    public override bool CheckActive() => false;

    private bool Valid(int target)
    {
        if ((uint)target >= Main.maxPlayers) return false;
        if (ArenaActive && !Arena.Contains(target)) return false;
        Player p = Main.player[target];
        return p.active && !p.dead && !p.ghost && NPC.Distance(p.Center) < 4000f;
    }

    // При новой атаке в группе выбираем следующего живого участника рядом.
    private void Pick(bool rotate)
    {
        if (!Host) return;
        int previous = NPC.target;
        if (ArenaActive)
        {
            if (rotate || !Valid(previous))
            {
                for (int j = 1; j <= Main.maxPlayers; j++)
                {
                    int id = (previous + j) % Main.maxPlayers;
                    if (!Valid(id)) continue;
                    NPC.target = id;
                    if (id != previous) NPC.netUpdate = true;
                    break;
                }
            }
            return;
        }
        if (rotate && Valid(previous))
        {
            for (int j = 1; j <= Main.maxPlayers; j++)
            {
                int k = (previous + j) % Main.maxPlayers;
                if (Valid(k) && NPC.Distance(Main.player[k].Center) <= 1650f)
                {
                    NPC.target = k;
                    break;
                }
            }
        }
        if (!Valid(NPC.target) || NPC.Distance(Main.player[NPC.target].Center) > 1800f)
            NPC.TargetClosest(false);
        if (previous != NPC.target) NPC.netUpdate = true;
    }

    private void Begin(Move move)
    {
        // Даже самая дальняя пика предыдущего залпа не должна долететь в
        // игрока с отключёнными крыльями или во время проводки лазера.
        if (move is Move.Sun or Move.Gaze or Move.Rite or Move.Ram) Clean(false);
        if (Valid(NPC.target))
        {
            float dx = NPC.Center.X - Main.player[NPC.target].Center.X;
            flank = Math.Abs(dx) < 48f ? Side : Math.Sign(dx);
        }
        if (move != Move.Requiem) Arena = null;
        NPC.ai[1] = (int)move;
        NPC.ai[2] = 0;
        NPC.dontTakeDamage = move is Move.Ascend or Move.Exit or Move.Requiem;
        NPC.netUpdate = true;
    }

    private void ChangePhase(int phase)
    {
        Clean(false);
        NPC.ai[0] = phase;
        NPC.ai[3] = 0;
        if (phase == 2 || (PracticePhase == phase && Eye == null))
        {
            companion = Terraria.NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X,
                (int)NPC.Center.Y - 86, ModContent.NPCType<Witness>(), ai0: NPC.whoAmI);
            if (Eye != null) Eye.netUpdate = true;
        }
        switch (phase)
        {
            case 2:
                Begin(Move.Arrival);
                EquinoxWorld.Tell("Call");
                break;
            case 3:
                Begin(Move.Split);
                EquinoxWorld.Tell(Eye == null ? "Alone" : "Together");
                break;
            case 4:
                Begin(Move.Ascend);
                EquinoxWorld.Tell("Moon");
                break;
        }
    }

    private void Clean(bool removeEye)
    {
        if (!Host) return;
        foreach (Projectile p in Main.ActiveProjectiles)
            if (p.ModProjectile is AstralStrike && (int)p.ai[2] == NPC.whoAmI) p.Kill();
        if (removeEye && Eye is NPC e)
        {
            e.active = false;
            if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC, number: e.whoAmI);
        }
    }

    // При false движок пропускает и добычу (включая общие правила), и OnKill.
    // Сначала засчитываем обычную победу и возвращаем отсчёт Лунного лорда.
    // Тренировка заканчивается в FinishRequiem, бегство при гибели игроков — в Leave.
    public override bool PreKill()
    {
        if (Host)
        {
            Clean(true);
            if (!Practice)
            {
                EquinoxWorld.Tell("Defeated");
                EquinoxWorld.Victory();
            }
        }
        return false;
    }

    private void Leave()
    {
        NPC.velocity = Vector2.Lerp(NPC.velocity, new Vector2(0, -14), .075f);
        if (!Host || Tick < 72) return;
        Clean(true);
        NPC.active = false;
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC, number: NPC.whoAmI);
    }

    public override void AI()
    {
        NPC.timeLeft = 600;
        if (Phase == 0)
        {
            if (!Host) return;
            NPC.ai[0] = 1;
            Begin(Move.Enter);
            Pick(false);
            if (Valid(NPC.target))
            {
                // Единственное размещение при создании, за пределами хитбокса игрока.
                Player owner = Main.player[NPC.target];
                NPC.Center = owner.Center + new Vector2(280 * owner.direction, -325);
                if (PracticePhase == 5)
                {
                    NPC.ai[0] = 4;
                    NPC.life = 1;
                }
                else if (PracticePhase > 1)
                {
                    NPC.life = Floor(PracticePhase - 1, NPC.lifeMax);
                    ChangePhase(PracticePhase);
                }
            }
        }

        if (Act == Move.Exit) { NPC.ai[2]++; Leave(); return; }
        if (ArenaActive && Arena.Update(Host)) NPC.netUpdate = true;
        if (!Valid(NPC.target)) Pick(false);
        if (!Valid(NPC.target))
        {
            if (Host) { Clean(true); Begin(Move.Exit); }
            return;
        }

        if (Host && Phase == 4 && NPC.life <= 1 && Act != Move.Ascend && Act != Move.Requiem)
            StartRequiem();
        if (Act == Move.Requiem)
        {
            Requiem(Main.player[NPC.target]);
            return;
        }

        if (Host)
        {
            int next = Next(Phase, NPC.life, NPC.lifeMax, Eye != null);
            // Даже при очень высоком уроне пара успевает провести первое солнце.
            if (next != Phase && !FirstSun) ChangePhase(next);
            else if (Tick >= Duration(Act) || (Eye == null && (Act == Move.Sun || Act == Move.Gaze)))
            {
                Pick(true);
                Move move = At(Phase, Step, Eye != null);
                NPC.ai[3]++;
                Begin(move);
            }
        }
        NPC.ai[2] = Math.Min(Tick + 1, Duration(Act));
        NPC.dontTakeDamage = Act == Move.Ascend || (FirstSun && NPC.life <= Floor(2, NPC.lifeMax));
        Player p = Main.player[NPC.target];
        Fly(p);
        // Переход через ±π не должен переворачивать оружие в середине замаха.
        float angle = Direction.ToRotation() + MathHelper.PiOver2;
        if (Act != previousPose || Tick == 1) WeaponAngle = MathHelper.WrapAngle(angle);
        else WeaponAngle += MathHelper.WrapAngle(angle - WeaponAngle);
        previousPose = Act;
        if (Host) Attacks(p);
        if (!Main.dedServ) Effects();
    }

    private void Fly(Player p)
    {
        bool ram = Act == Move.Ram;
        if (ram && Tick >= AimLock && Tick < Brake)
        {
            // От начала разметки до старта рывка заморожены и ось, и начало полосы.
            if (Host && Tick == AimLock)
            {
                Vector2 mark = p.Center + Clamp(p.velocity * 30f, 340f);
                Direction = (mark - NPC.Center).SafeNormalize(Vector2.UnitY);
                NPC.netUpdate = true;
            }
            NPC.velocity = Dashing ? Direction * DashSpeed : Vector2.Zero;
            return;
        }
        if (ram && Tick == Brake) NPC.velocity *= .32f;
        bool overhead = Act is Move.Rain or Move.Constellation;
        bool stop = (Act == Move.Gaze && Tick > 24) || (Act == Move.Rite && Tick > 60)
            || (Act == Move.Ascend && Tick > 55) || (Act == Move.Sun && Tick > 38);
        float bob = 21f * MathF.Sin(Tick * .047f);
        // Для бросков сохраняем ближнюю сторону, чтобы не лететь сквозь цель.
        int side = Act is Move.Thrust or Move.Fan or Move.Crown or Move.Ram or Move.Gaze ? flank : Side;
        Vector2 offset = overhead ? new Vector2(0, -326 + bob)
            : new Vector2(side * (ram ? 505 : 480), (ram ? -75 : -186) + bob);
        // Во время обряда и поглощения оставляем место над головой для диска.
        if (Act == Move.Sun) offset = new Vector2(flank * 250, -203 + bob);
        if (Act == Move.Rite) offset = new Vector2(flank * 258, -134 + bob);
        if (Act == Move.Ascend) offset = new Vector2(flank * 215, -94 + bob);
        Vector2 dest = p.Center + offset + Clamp(p.velocity * 10, 124);
        float speed = NPC.Distance(p.Center) > 920 ? 34f : ram ? 22f : 19f;
        NPC.velocity = stop ? NPC.velocity * .79f : Steer(dest - NPC.Center, NPC.velocity, speed);
        if (ram && Tick >= AimLock - 6 && Tick < AimLock) NPC.velocity *= .62f;
        if (!ram || Tick < AimLock)
        {
            Vector2 look = (p.Center + Clamp(p.velocity * 15, 196) - NPC.Center).SafeNormalize(Vector2.UnitY);
            float turn = MathHelper.WrapAngle(look.ToRotation() - Direction.ToRotation());
            Direction = Direction.RotatedBy(MathHelper.Clamp(turn, -.16f, .16f));
        }
    }

    private void Effects()
    {
        Lighting.AddLight(NPC.Center, Phase == 4 ? new Vector3(.28f,.54f,.91f) : new Vector3(.69f,.5f,.28f));
        if (Tick == 1 && Act is Move.Rite or Move.Arrival or Move.Split or Move.Ascend or Move.Sun)
            SoundEngine.PlaySound(SoundID.Item29 with { Volume = .57f, Pitch = -.24f }, NPC.Center);
        if (Act == Move.Ram && Tick == Launch)
            SoundEngine.PlaySound(SoundID.Item74 with { Volume = .56f }, NPC.Center);
        if (Act == Move.Sun && Tick == SunOn)
            SoundEngine.PlaySound(SoundID.Item4 with { Volume = .6f, Pitch = -.32f }, NPC.Center);
        if (Act == Move.Ascend && (Tick == 59 || Tick == 145))
            SoundEngine.PlaySound(SoundID.Item14 with { Volume = .48f, Pitch = -.38f }, NPC.Center);
    }
}

using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using static gegwdwdw.RelicBalance;

namespace gegwdwdw;

// Значок в полосе усилений. Таймер доступности проверяет RelicState, выдача значка командой не ускоряет фазу.
public sealed class BorrowedTime : ModBuff
{
    // Путь внутри архива мода без расширения PNG. Имя должно совпадать с ресурсом.
    public override string Texture => Mod.Name + "/Relics/BorrowedTime";
    // Усиление зависит от текущего таймера и не сохраняется при выходе из мира.
    public override void SetStaticDefaults() => Main.buffNoSave[Type] = true;
    // Убираем значок, когда окно возврата времени закрылось. Учитываем смещение списка после удаления.
    public override void Update(Player player, ref int buffIndex)
    {
        if (player.GetModPlayer<RelicPlayer>().State.BorrowLeft <= 0) player.DelBuff(buffIndex--);
    }
}

// Этот значок показывает оставшееся время усиления Вуали. У Маятника один общий
// значок «Время в долг» для дополнительного урона и восстановления режима.
public sealed class SpiritAfterglow : ModBuff
{
    // Используем готовую одиночную иконку Савана 32×32 без новой текстуры инвентаря.
    public override string Texture => RelicArt.Folder(Relic.LostShroud) + "/Icon";
    // После перезахода временное усиление не восстанавливается.
    public override void SetStaticDefaults() => Main.buffNoSave[Type] = true;
    // Раннее снятие аксессуара удаляет значок. Сам бонус принадлежит таймеру игрока.
    public override void Update(Player player, ref int buffIndex)
    {
        if (player.GetModPlayer<RelicPlayer>().State.EchoLeft <= 0) player.DelBuff(buffIndex--);
    }
    // Фактическое число в подсказке берём из тех же правил, что и при расчёте оружия.
    public override void ModifyBuffText(ref string buffName, ref string tip, ref int rare)
    {
        int rank = Main.LocalPlayer.GetModPlayer<RelicPlayer>().Rank(Branch.Veil);
        tip = Terraria.Localization.Language.GetTextValue("Mods.gegwdwdw.RelicInfo.Echo", (int)MathF.Round(EchoPower(rank) * 100));
    }
}

// Послесвечение и ускорение имеют разные таймеры. Значок шага не даёт бонус сам по себе.
public sealed class VeilStep : ModBuff
{
    public override string Texture => RelicArt.Folder(Relic.ShadowScrap) + "/Icon";
    public override void SetStaticDefaults() => Main.buffNoSave[Type] = true;

    public override void Update(Player player, ref int buffIndex)
    {
        if (player.GetModPlayer<RelicPlayer>().State.EscapeLeft <= 0) player.DelBuff(buffIndex--);
    }

    public override void ModifyBuffText(ref string buffName, ref string tip, ref int rare)
    {
        int rank = Main.LocalPlayer.GetModPlayer<RelicPlayer>().Rank(Branch.Veil);
        tip = Terraria.Localization.Language.GetTextValue("Mods.gegwdwdw.RelicInfo.StepSpeed", EscapePercent(rank));
    }
}

// Движение изменяем только через штатные хуки игрока. Состояние анимации вычисляется после столкновений.
public sealed partial class RelicPlayer
{
    // Координаты отражений хранятся в мире и не сдвигаются вместе с камерой.
    private Vector2 exitOrigin, exitDrift;
    internal int WingFrame, Still, PhaseExit, ReadyFlash, VeilFade;
    internal string WingPose = "Idle";
    internal bool VeilLeft;
    // Запоминаем точную ступень. Замена во время неуязвимости не выдаёт усиление старшей ступени.
    private Relic veilAtEntry;
    // Сравниваем текущую вещь с надетой на момент входа в фазу.
    private bool KeepsVeil => veilAtEntry != Relic.None && Select(equipped, Branch.Veil) == veilAtEntry;
    private bool inPhase, hadWings, hadClock, wasFlying, wasGrounded, wasCooling;
    private float savedFlight, descent, previousY, gravity;
    private bool fast, diving;
    private int launchAge, landAge;
    // Езда, захват крюком и движение по верёвке исключают обычный полёт.
    private bool Free => !Player.mount.Active && Player.grappling[0] < 0 && !Player.pulley;
    // Нулевая скорость при зависании или в вершине прыжка ещё не означает касание поверхности.
    private bool Grounded => Player.velocity.Y == 0 && Free && (Player.onTrack ||
        Collision.SolidCollision(Player.position + new Vector2(0, Player.gravDir * 2f),
            Player.width, Player.height, true));

    // В начале мира и после смерти сбрасываем только привязанные к месту и движению эффекты.
    private void ClearMotion()
    {
        inPhase = hadWings = hadClock = VeilLeft = wasFlying = wasGrounded = false;
        fast = diving = wasCooling = false;
        descent = gravity = 0;
        Still = PhaseExit = ReadyFlash = VeilFade = launchAge = landAge = WingFrame = 0;
        WingPose = "Idle";
        // После смерти или входа в мир остаток рывка не переносим.
        shieldDashAge = shieldDashDirection = 0;
        shieldStepSpeed = 0f;
        // При смене мира и после смерти не продолжаем старую анимацию удара.
        ResetShieldPose();
        ResetAttire();
        ClearPose();
    }
    // Счётчик игрового мира может начинаться заново. Предыдущее время отправки сети уже неприменимо.
    public override void OnEnterWorld()
    {
        RetiredMarshMaterials.ClearPlayer(Player);
        ClearMotion();
        lastVisual = nextRequest = nextVisual = 0;
        State.EchoLeft = State.EscapeLeft = State.BorrowLeft = 0;
        veilAtEntry = Relic.None;
        State.ClearWard();
        ClearStatusIcons();
        State.CloseBook();
    }

    // Clock уже обновлён независимо от порядка двух ModPlayer. Переход обрабатываем один раз.
    public override void PostUpdateMiscEffects()
    {
        // Оба таймера и экипировка к этому моменту уже проверены. Режим Духа
        // показываем и у персонажа без реликвий, в том числе при скрытой броне.
        SyncStatusIcons();
        if (Player.dead || Player.ghost) return;
        if (PhaseExit > 0) PhaseExit--;
        if (ReadyFlash > 0) ReadyFlash--;
        if (VeilFade > 0) VeilFade--;
        if (inPhase != Clock.Active)
        {
            inPhase = Clock.Active;
            if (inPhase) EnterSpirit();
            else LeaveSpirit();
        }
        if (wasCooling && Clock.Ready) ReadyFlash = 16;
        wasCooling = Clock.CooldownLeft > 0;

        // Снятый в середине фазы предмет не даёт отложенную награду при обратном надевании.
        VeilLeft &= KeepsVeil;
        hadClock &= Wears(Relic.TemplePendulum);
        hadWings &= Wears(Relic.ProcessionWings);
        if (inPhase && hadWings) AddWeaponBonus(SpiritFlightDamage);
        // Выход уже обработан. Усиление входит в урон оружия один раз в этом же тике.
        if (!inPhase && State.EchoLeft > 0 && KeepsVeil)
            AddWeaponBonus(EchoPower(Info(veilAtEntry).Rank));

        // Снижает приоритет героя при обычном выборе цели, в том числе на сервере.
        // Не трогаем появление врагов, их ИИ и уже запущенные атаки.
        if (!inPhase && State.EscapeLeft > 0 && KeepsVeil)
            Player.aggro -= AggroReduction;
    }

    // Запоминаем снаряжение до начала полёта. Максимум времени берём с учётом модификаторов игрока.
    private void EnterSpirit()
    {
        State.EchoLeft = State.EscapeLeft = State.BorrowLeft = 0;
        veilAtEntry = Select(equipped, Branch.Veil);
        VeilLeft = KeepsVeil;
        VeilFade = 0;
        hadClock = Wears(Relic.TemplePendulum);
        hadWings = Wears(Relic.ProcessionWings);
        if (!hadWings) return;
        int maximum = Player.wingTimeMax > 0 ? Player.wingTimeMax : FlightTicks;
        savedFlight = Player.wingTime = Math.Min(maximum, Player.wingTime + maximum * RecoveryPart);
    }

    // Общий переход фазы запускает ускорение на сервере и у наблюдателей.
    private void LeaveSpirit()
    {
        if (hadWings && Wears(Relic.ProcessionWings)) PhaseExit = 22;
        // Снятие брони прерывает режим без временных усилений.
        bool completed = PhaseArmor.WornBy(Player) == Clock.Armor &&
            Player.GetModPlayer<PhasePlayer>().EquippedDuration > 0;
        if (completed && VeilLeft && KeepsVeil)
        {
            State.EchoLeft = EchoWindow(Info(veilAtEntry).Rank);
            if (Owner && !hadClock) Player.AddBuff(ModContent.BuffType<SpiritAfterglow>(), State.EchoLeft);
            State.EscapeLeft = EscapeTicks;
            if (Owner) Player.AddBuff(ModContent.BuffType<VeilStep>(), EscapeTicks);
            if (!Main.dedServ && Shows(veilAtEntry))
            {
                // Один снимок в точке выхода. При остановке сдвигаем мираж вбок,
                // чтобы игрок не закрывал его собой. За бегущим игроком он не следует.
                FreezePose();
                exitOrigin = Player.Center;
                bool moving = Math.Abs(Player.velocity.X) > .5f;
                int side = moving ? Math.Sign(Player.velocity.X) : Player.direction;
                exitDrift = new Vector2(-side * (moving ? 5f : 20f), -Player.gravDir * 4f);
                VeilFade = ShadowTicks;
            }
        }
        VeilLeft = false;
        if (completed && hadClock && Wears(Relic.TemplePendulum))
        {
            State.StartBorrowing();
            if (Owner) Player.AddBuff(ModContent.BuffType<BorrowedTime>(), DebtWindow);
            if (!Main.dedServ && Shows(Relic.TemplePendulum))
                SoundEngine.PlaySound(SoundID.Unlock with { Volume = .65f, Pitch = -.3f }, Player.Center);
        }
        hadClock = hadWings = false;
    }

    // Пикирование по-прежнему учитывает бонусы к урону Spirit.
    private int Scaled(int damage) => Math.Max(1, (int)Player.GetTotalDamage(Spirit.Instance).ApplyTo(damage));

    // Короткое ускорение после выхода не требует крыльев и не умножает текущую скорость каждый тик.
    public override void PostUpdateRunSpeeds()
    {
        if (!inPhase && State.EscapeLeft > 0 && KeepsVeil && Free)
        {
            float factor = 1f + EscapePercent(Info(veilAtEntry).Rank) / 100f;
            Player.maxRunSpeed *= factor;
            Player.accRunSpeed *= factor;
            Player.runAcceleration *= factor;
            Player.runSlowdown *= factor;
        }
        // Бонус скорости в воздухе действует поверх текущих пределов бега Terraria.
        if (!Free || !Wears(Relic.ProcessionWings) || Grounded) return;
        Player.maxRunSpeed *= 1f + AirSpeed;
        Player.accRunSpeed *= 1f + AirSpeed;
        if (inPhase && hadWings) Player.runAcceleration *= AirControl;
    }

    // На свободном пути восемь шагов по 6 пикселей дают три дополнительных блока.
    // Длительность удара и перезарядку по-прежнему задаёт Terraria.
    private const int ShieldDashSteps = 8;
    private const float ShieldStep = 3 * 16f / ShieldDashSteps;
    private int shieldDashAge, shieldDashDirection;
    private float shieldStepSpeed;

    // eocDash ведёт игра. За один рывок даём только одну серию шагов, в том числе
    // при смене аксессуаров или удержании клавиши. В слоте стиля Wears вернёт false.
    private void ExtendShieldDash()
    {
        if (Player.dash != 2 || Player.eocDash <= 0)
        {
            shieldDashAge = 0;
            return;
        }

        if (shieldDashAge >= ShieldDashSteps) return;
        if (shieldDashAge == 0) shieldDashDirection = Math.Sign(Player.velocity.X);

        // eocHit содержит номер поражённой цели. Отскок и движение от стены
        // не ускоряем. При встречном вводе игрок может прервать усиление.
        bool braking = shieldDashDirection > 0 ? Player.controlLeft : Player.controlRight;
        if (!Wears(Relic.WispShield) || !Free || Player.dead || Player.ghost || braking
            || Player.eocHit >= 0 || Player.velocity.X * shieldDashDirection <= 0f)
        {
            shieldDashAge = ShieldDashSteps;
            return;
        }

        // Изменяем скорость только на один шаг до штатной проверки столкновений.
        // Игрок проходит путь обычным движением, без переноса сквозь тайлы.
        shieldDashAge++;
        Player.velocity.X += shieldDashDirection * ShieldStep;
        shieldStepSpeed = Player.velocity.X;
    }

    // Снимаем только нашу прибавку. Остановку у стены, смену направления
    // или толчок, который уже изменил скорость во время движения, оставляем игре.
    private void FinishShieldStep()
    {
        if (shieldStepSpeed == 0f) return;
        if (Math.Abs(Player.velocity.X - shieldStepSpeed) < .001f)
            Player.velocity.X -= shieldDashDirection * ShieldStep;
        else
            shieldDashAge = ShieldDashSteps;
        shieldStepSpeed = 0f;
    }

    // Рывок доступен без крыльев и в обеих формах. Затем запоминаем скорость
    // падения для прежней проверки приземления крыльев.
    public override void PreUpdateMovement()
    {
        ExtendShieldDash();
        if (!Free || !Wears(Relic.ProcessionWings) || inPhase || Player.wet || Player.gravDir != gravity)
        {
            gravity = Player.gravDir;
            ResetDive();
            return;
        }
        bool hover = Player.controlJump && Player.controlDown && Player.wingTime > 0 && !Grounded;
        if (hover)
        {
            Player.velocity.Y = .0001f * Player.gravDir;
            ResetDive();
            return;
        }
        float vy = Player.velocity.Y * Player.gravDir;
        if (vy <= 0) { ResetDive(); return; }
        // После достижения скорости пикирования кнопку надо удерживать до самого приземления.
        if (vy >= DiveSpeed && !fast) { fast = true; diving = Player.controlDown; }
        if (fast && !Player.controlDown) diving = false;
        previousY = Player.Center.Y;
    }

    // Сбрасываем непрерывную дистанцию и признаки удержания вниз, сохраняя новую точку отсчёта.
    private void ResetDive()
    {
        fast = diving = false;
        descent = 0;
        previousY = Player.Center.Y;
    }

    // Положение проверяется после обработки тайлов. Телепортация не считается падением.
    private void Landing(bool ground)
    {
        float dy = (Player.Center.Y - previousY) * Player.gravDir;
        if (dy < 0 || dy > 48 || !Wears(Relic.ProcessionWings) || !Free || inPhase) ResetDive();
        else descent += dy;
        if (!ground) return;
        if (Owner && State.DiveLock == 0 && CanDive(descent, fast, diving, Player.controlDown))
        {
            State.DiveLock = DiveDelay;
            Vector2 feet = Player.Center + Vector2.UnitY * (Player.gravDir * Player.height * .5f);
            Launch(Attack.Cathedral, feet, Scaled(DiveDamage), null);
        }
        ResetDive();
    }

    // Отдельный счётчик нужен, чтобы взлёт и посадка всегда начинались с первого кадра.
    private void Animate(bool ground)
    {
        UpdateCloth();
        bool moving = Player.velocity.LengthSquared() > .1f;
        Still = moving || !ground ? 0 : Math.Min(Still + 1, 3600);
        // При смене снаряжения и езде не переносим прерванные взлёт и посадку.
        bool flying = Free && !ground && Player.controlJump && Player.wingTime > 0;
        if (!Free || !Shows(Relic.ProcessionWings) || inPhase)
        {
            wasFlying = false;
            landAge = launchAge = 0;
        }
        else if (ground)
        {
            if (!wasGrounded && wasFlying) landAge = 16;
            wasFlying = false;
            launchAge = 0;
        }
        else
        {
            landAge = 0;
            if (flying && !wasFlying) launchAge = 16;
            if (flying) wasFlying = true;
            if (!flying || Player.controlDown) launchAge = 0;
        }
        wasGrounded = ground;

        // При отпускании прыжка на подъёме персонаж ещё в воздухе. Возвращать
        // наземный престол до приземления нельзя, даже если скорость на миг равна нулю.
        string pose = inPhase ? "Spirit" : !Free ? "Idle" :
            ground ? (landAge > 0 ? "Land" : moving ? "Walk" : "Idle") :
            !flying ? "Glide" : Player.controlDown && !Player.wet ? "Hover" :
            launchAge > 0 ? "Takeoff" : "Flight";
        WingFrame = WingPose == pose ? (WingFrame + 1) % 5760 : 0;
        WingPose = pose;
        if (launchAge > 0) launchAge--;
        if (landAge > 0) landAge--;
    }

    // Возвращаем ровно потраченное время. Приземление и другие источники восстановления не отменяем.
    public override void PostUpdate()
    {
        // Убираем разовый импульс до любых ранних выходов и расчёта следующего тика.
        FinishShieldStep();
        // К этому моменту Terraria уже проверила попадание щитом. Обновляем
        // визуальное движение и при скрытом аксессуаре, до проверок видимости.
        if (!Main.dedServ) UpdateShieldPose();
        if (Player.dead || Player.ghost) return;
        if (inPhase && hadWings)
        {
            savedFlight = Math.Max(savedFlight, Player.wingTime);
            Player.wingTime = Math.Min(savedFlight, Player.wingTimeMax);
        }
        // Если реликвий нет, незачем опрашивать коллизии земли и рассчитывать движение слоёв.
        if (visible == 0 && !Main.dedServ) ResetAttire();
        if (equipped == 0 && visible == 0)
        {
            ResetDive();
            Still = 0;
            wasFlying = wasGrounded = false;
            launchAge = landAge = WingFrame = 0;
            WingPose = "Idle";
            PublishVisuals();
            return;
        }
        bool ground = Grounded;
        Landing(ground);
        if (!Main.dedServ && visible != 0) Animate(ground);
        PublishVisuals();
    }
}

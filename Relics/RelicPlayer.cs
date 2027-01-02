using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using static gegwdwdw.RelicBalance;

namespace gegwdwdw;

// Один ModPlayer разбит на файлы по задачам. Здесь собираются слоты и обрабатываются попадания.
// RelicMovement управляет физикой и фазой. RelicNetwork передаёт состояние другим игрокам.
public sealed partial class RelicPlayer : ModPlayer
{
    // Две независимые маски. Одна нужна для боя, другая для внешнего вида и сочетаний.
    private int equipped, visible;
    internal int[] Dyes;
    internal RelicState State;
    // Отдельно запоминаем только долю урона от реликвий. Это позволяет округлить её
    // один раз на оружии и не усиливать посторонние модификаторы или снаряды.
    internal float WeaponBonus { get; private set; }

    // Постоянные и временные проценты проходят через одну точку. Повторного умножения нет.
    private void AddWeaponBonus(float value)
    {
        WeaponBonus += value;
        Player.GetDamage(Spirit.Instance) += value;
    }
    // Берём таймер именно этого игрока, чтобы не смешать откаты разных участников.
    internal PhaseClock Clock => Player.GetModPlayer<PhasePlayer>().Clock;
    // Только локальный владелец порождает свои дополнительные атаки.
    internal bool Owner => Player.whoAmI == Main.myPlayer;
    // У каждого номера Relic собственный бит в маске слотов. Значения должны оставаться меньше 32.
    private static int Bit(Relic id) => 1 << (int)id;
    // Учитываем только функциональные слоты, включая скрытые.
    internal bool Wears(Relic id) => (equipped & Bit(id)) != 0;
    // Проверяем видимость предмета независимо от его участия в расчёте урона.
    internal bool Shows(Relic id) => (visible & Bit(id)) != 0;
    // Сравниваем надетую вещь с победителем ветви, чтобы не складывать одинаковые эффекты.
    internal bool Enabled(Relic id) => Wears(id) && Select(equipped, Info(id).Family) == id;
    // Результат выбирается по маске всех слотов. Работает и до PostUpdateEquips при запросе фазы.
    internal int Rank(Branch family) => Info(Select(equipped, family)).Rank;
    // Скорость и значок читают один результат. Вне фазы, на откате и после смерти
    // прибавки нет. Маска боевых слотов пересобирается каждый тик в ResetEffects и Equip.
    internal int SpiritSpeedPercent => Clock.Active && !Player.dead && !Player.ghost
        ? Info(Select(equipped, Branch.Gale)).SpiritSpeedPercent : 0;

    // Храним прошлые ранги для сброса зарядов именно той ветви, которая изменилась.
    private readonly record struct Loadout(int Pulse, int Book, int Bell);
    private Loadout last;
    // Добавляем видимость без выдачи боевых свойств.
    internal void Show(Relic id) => visible |= Bit(id);
    // Боевой слот всегда записываем в equipped. Флажок скрытия меняет только visible.
    internal void Equip(Relic id, bool hidden)
    {
        equipped |= Bit(id);
        if (!hidden) Show(id);
    }

    // Не используем инициализаторы массивов на прототипе ModPlayer. Игроки не делят состояние.
    public override void Initialize()
    {
        State = new RelicState(Main.maxNPCs);
        Dyes = new int[Slots];
        PrepareVisuals();
    }

    // Сброс только краткосрочных флагов. Заряды и откаты сохраняются между тиками.
    public override void ResetEffects()
    {
        equipped = visible = 0;
        WeaponBonus = 0;
        Array.Clear(Dyes);
    }
    // Откаты считаются до проверки новых ударов, даже если на текущем тике слоты ещё пусты.
    public override void PreUpdate() => State.Advance();

    // После смерти не остаются цели или заряды. Откаты продолжают идти.
    public override void UpdateDead()
    {
        ResetEffects();
        State.Advance();
        State.EchoLeft = State.EscapeLeft = State.BorrowLeft = 0;
        ClearAbsent();
        ClearMotion();
        // После смерти обычные обновления усилений могут не вызываться.
        ClearStatusIcons();
    }

    // Таймер фазы сам фиксирует эти значения при нажатии V. Переодевание не меняет начатый цикл.
    internal int ExtraDuration => Extension(Rank(Branch.Veil));
    // Передаём базовый откат и уже рассчитанную длительность в общее правило ограничения.
    internal int RecoveryTicks(int duration) => Recovery(PhaseRules.GlobalCooldownTicks, duration, Rank(Branch.Veil));

    // Только после обхода всех слотов известна корона. Порядок надевания компонентов не важен.
    public override void PostUpdateEquips()
    {
        ClearAbsent();
        for (Relic id = Relic.HollowHeart; (int)id < Slots; id++)
        {
            if (!Enabled(id)) continue;
            Bonus b = Info(id).Stats;
            AddWeaponBonus(b.Damage);
            // Целый бонус коры не пропадает при округлении малого урона стилета.
            Player.GetDamage(Spirit.Instance).Flat += b.Flat;
            Player.statDefense += b.Defense;
            Player.GetCritChance(Spirit.Instance) += b.Crit;
            Player.GetAttackSpeed(Spirit.Instance) += b.Speed;
            Player.GetArmorPenetration(Spirit.Instance) += b.Pierce;
        }
        // Свет от сердца тоже можно скрыть. Реальный урон по-прежнему определяется Enabled.
        if (Enabled(Relic.HollowHeart) && Shows(Relic.HollowHeart) && !Main.dedServ)
            Lighting.AddLight(Player.Center, .06f, .24f, .21f);
        if (Wears(Relic.ProcessionWings))
        {
            Player.noFallDmg = true;
            if (Free && !Grounded) Player.GetAttackSpeed(Spirit.Instance) += AirAttackSpeed;
        }
    }

    // При смене ступени заряд исчезает, остальные таймеры продолжают идти.
    private void ClearAbsent()
    {
        var next = new Loadout(Rank(Branch.Pulse), Rank(Branch.Book), Rank(Branch.Bell));
        if (next.Pulse != last.Pulse || next.Pulse == 0) State.Heart = State.HeartFlash = 0;
        if (next.Bell == 0 || (Owner && next.Bell != last.Bell)) State.ClearWard();
        if (!KeepsVeil) State.EchoLeft = State.EscapeLeft = VeilFade = 0;
        if (next.Book != last.Book || next.Book == 0) State.CloseBook();
        else if (State.LastTarget >= 0)
        {
            int slot = State.LastTarget;
            if (!Main.npc[slot].active || State.Book[slot].Generation != RelicTarget.Serial(Main.npc[slot]))
                State.Book[slot] = default;
        }
        last = next;
        if (!Wears(Relic.AbsentCrown)) State.Witnesses = 0;
        if (!Wears(Relic.TemplePendulum)) State.BorrowLeft = 0;
    }

    // Итоговый урон любого попадания, независимо от его источника. До OnHurt
    // защита остаётся готовой, поэтому уклонение и неуязвимость не тратят её.
    public override void ModifyHurt(ref Player.HurtModifiers modifiers)
    {
        if (Owner && State.WardReady && !Clock.Active)
            modifiers.FinalDamage *= 1f - WardReduction(last.Bell);
    }

    public override void OnHurt(Player.HurtInfo info)
    {
        // Только подтверждённый урон по владельцу расходует оболочку. Снятие
        // аксессуара, уклонение и сетевые копии персонажа не запускают звук.
        if (Owner && State.WardReady && !Clock.Active && info.Damage > 0)
        {
            State.SetWardHits(0);
            SyncWardIcon();
            // Лёгкий разброс высоты смягчает повторы. Громкость регулируется здесь.
            if (!Main.dedServ)
                SoundEngine.PlaySound(new SoundStyle("gegwdwdw/Relics/Sounds/WardBreak")
                    { Volume = .55f, PitchVariance = .065f, MaxInstances = 2 }, Player.Center);
        }
    }

    // Фильтр общий для изменения урона и последующих событий. EchoStrike проходит как Spirit.
    private bool Weapon(Projectile p) => Owner && p.owner == Player.whoAmI && p.friendly && !p.hostile
        && p.ModProjectile is not RelicStrike && p.DamageType.CountsAsClass(Spirit.Instance);

    // Перед расчётом прямого удара учитываем крит и метки только для подходящего оружия.
    public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers)
    {
        if (Owner && item.DamageType.CountsAsClass(Spirit.Instance)) Amend(target, ref modifiers);
    }
    // Аналогичная проверка для снаряда. Собственные дополнительные атаки не получают повторного усиления.
    public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
    {
        if (Weapon(proj)) Amend(target, ref modifiers);
    }

    // Удар, который расходует три метки, ещё получает их полный бонус.
    private void Amend(NPC target, ref NPC.HitModifiers modifiers)
    {
        modifiers.CritDamage *= CritPower(Rank(Branch.Glass));
        int rank = Rank(Branch.Book);
        if (rank == 0 || (uint)target.whoAmI >= Main.maxNPCs) return;
        ref var entry = ref State.Book[target.whoAmI];
        if (entry.Generation == RelicTarget.Serial(target)) modifiers.SourceDamage *= 1f + Mark(rank) * entry.Count;
    }

    // И предмет, и его снаряд могут быть источниками урона. Каждый вызов соответствует реальному удару.
    public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Owner && item.DamageType.CountsAsClass(Spirit.Instance)) Strike(target, hit, damageDone);
    }
    // После подтверждения урона обновляем счётчики. Фильтр исключает цепочки от дополнительных атак.
    public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Weapon(proj)) Strike(target, hit, damageDone);
    }

    // Манекен подходит для проверки срабатываний. Служебные NPC и союзники не подходят.
    // Берём урон оружия до крита и защиты. При добивании он не ограничен остатком здоровья цели.
    private void Strike(NPC target, NPC.HitInfo hit, int done)
    {
        if (equipped == 0 || (uint)target.whoAmI >= Main.maxNPCs || target.friendly
            || target.ModNPC is MarshSpirits.VowMark) return;
        bool dummy = target.type == NPCID.TargetDummy;
        // У тренировочной цели здоровье может не измениться. Достаточно подтверждённого
        // попадания с ненулевым уроном. У противников требуем реальной потери здоровья.
        if (dummy ? hit.Damage <= 0 : done <= 0 || target.lifeMax <= 5) return;
        State.SelectArena(dummy);
        int source = Math.Max(1, hit.SourceDamage);

        // Манекен не сокращает откат неуязвимости. На настоящем противнике хватит обычного удара.
        if (!dummy && Wears(Relic.TemplePendulum) && !Clock.Active && State.BorrowLeft > 0)
            RequestRefund();

        // Для каждой ветви выбираем один ранг. Ношение компонентов вместе с финалом
        // не даёт второго щита, дополнительных осколков или повторной прибавки урона.
        int heart = Rank(Branch.Pulse), glass = Rank(Branch.Glass);
        int book = Rank(Branch.Book), bell = Rank(Branch.Bell);
        if (heart > 0 && State.Pulse(heart))
            Launch(Attack.Wisp, Player.Center, Portion(source, Spark(heart)), target);
        if (glass > 0 && hit.Crit && State.Refract(glass))
            Launch(Attack.Lens, target.Center, Portion(source, Shard(glass)), target, Pieces(glass));
        if (book > 0 && State.WriteName(target.whoAmI, RelicTarget.Serial(target), hit.Crit, book))
        {
            // Сообщаем слою над NPC о фактическом расходе. Урон и росчерк не зависят от видимости.
            if (!Main.dedServ && Shows(BookSource)) target.GetGlobalNPC<RelicTarget>().MarkSpent(BookSource);
            Launch(Attack.Crossout, target.Center, Portion(source, Crossout(book)), target);
        }
        if (bell > 0 && !State.WardReady)
        {
            State.SetWardHits(State.WardHits + 1);
            // Попадание снаряда может произойти уже после обновления игрока.
            if (State.WardReady) SyncWardIcon();
        }
        if (Wears(Relic.AbsentCrown) && State.Witness())
            Launch(Attack.Verdict, target.Center, Portion(source, SlashDamage), target);
    }
}

// Новый номер при каждом создании NPC исключает перенос записи или суда после повторного использования слота.
public sealed partial class RelicTarget : GlobalNPC
{
    // Каждой цели нужен отдельный номер поколения для проверки повторного использования слота.
    public override bool InstancePerEntity => true;
    private static int next;
    private int generation;
    // Присваиваем новому NPC номер поколения, даже если его слот уже использовался.
    public override void OnSpawn(NPC npc, IEntitySource source) => generation = ++next;
    // Номер поколения отличает новую цель от убитого ранее NPC в той же ячейке.
    internal static int Serial(NPC npc) => npc.GetGlobalNPC<RelicTarget>().generation;
}

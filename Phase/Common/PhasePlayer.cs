using System;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace gegwdwdw;

// Основной обработчик способности. tModLoader вызывает эти методы для каждого персонажа.

public sealed class PhasePlayer : ModPlayer
{
    // Личный таймер. EquippedDuration показывает доступное время в тиках для текущей брони.
    public PhaseClock Clock { get; private set; }
    public int EquippedDuration { get; private set; }
    // Свою смену брони учитываем сразу. Для удалённых игроков ждём решения
    // сервера, так как их экипировка и таймер могут прийти в разных пакетах.
    private bool ChecksArmor => Main.netMode != NetmodeID.MultiplayerClient || Player.whoAmI == Main.myPlayer;
    // Нажатие ждёт проверки экипировки. protectedLife запоминает здоровье во время фазы.
    private bool requested;
    // «Цена времени» блокирует вход в фазу до конца действия, даже при снятии Маятника.
    private bool PayingPrice => Player.GetModPlayer<PendulumPlayer>().Active;
    // Солнце запрещает только новый вход. Проверяем и у клиента, и при обработке
    // запроса сервером. Уже активная форма доходит до конца своего таймера.
    internal bool SunLocked => Equinox.Aster.SunAt(Player);
    private int protectedLife;
    // Доля единицы здоровья от прошлых попаданий в текущей форме духа.
    // У каждого игрока свой остаток. Тип decimal сохраняет точные доли.
    private decimal rapierHealRemainder;
    // Остаток вспышки, её направление и координаты нужны только для графики.
    internal int BurstLeft { get; private set; }
    internal bool Entering { get; private set; }
    internal Vector2 BurstCenter { get; private set; }

    // Отдельный экземпляр таймера исключает общий откат между игроками.
    public override void Initialize() => Clock = new PhaseClock();

    // JustPressed срабатывает один раз на нажатие. В сети старт подтверждает сервер.
    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if (Player.whoAmI != Main.myPlayer || Player.dead || Player.ghost || PayingPrice || SunLocked || !Clock.Ready
            || PhaseRules.ActivateKey?.JustPressed != true) return;
        // Без полного сета нашего мода даже не отправляем запрос на активацию.
        // Сервер повторно проверяет броню в PostUpdateEquips.
        if (!PhaseRules.IsModSet(Player)) return;
        if (Main.netMode == NetmodeID.MultiplayerClient)
            PhaseNetwork.SendRequest(Mod);
        else QueueRequest();
    }

    // Запоминаем одно нажатие до проверки комплекта в этом же игровом такте.
    public void QueueRequest()
    {
        if (Main.netMode != NetmodeID.MultiplayerClient && !PayingPrice && !SunLocked && Clock.Ready) requested = true;
    }

    // В начале каждого тика обновляем таймер. Потеря комплекта или смерть прерывает фазу.
    public override void PreUpdate()
    {
        if (BurstLeft > 0) BurstLeft--;
        bool wasActive = Clock.Active;
        Clock.Tick();
        if (Player.dead || Player.ghost)
        {
            requested = false;
            EquippedDuration = 0;
            Clock.Stop();
        }
        else if (Clock.Active && ChecksArmor && PhaseArmor.WornBy(Player) != Clock.Armor)
            Clock.Stop();

        if (wasActive && !Clock.Active) Transition(false);
    }

    // Броня уже обновлена. Здесь проверяем комплект и применяем бонусы на текущий тик.
    public override void PostUpdateEquips()
    {
        // Аксессуар меняет длительность только у разрешённого комплекта из основного проекта.
        var relics = Player.GetModPlayer<RelicPlayer>();
        int basic = PhaseRules.DurationTicks(Player);
        bool usesVeil = basic > 0 && relics.Rank(Branch.Veil) > 0;
        EquippedDuration = usesVeil ? basic + relics.ExtraDuration : basic;
        int recovery = usesVeil ? relics.RecoveryTicks(EquippedDuration) : PhaseRules.GlobalCooldownTicks;
        if (Clock.Active && ChecksArmor
            && (EquippedDuration == 0 || PhaseArmor.WornBy(Player) != Clock.Armor))
        {
            Clock.Stop();
            Transition(false);
        }

        // Даже если кнопку нажали в момент переодевания, проверяется фактически надетая броня.
        if (requested)
        {
            requested = false;
            if (Player.active && !Player.dead && !Player.ghost && !PayingPrice && !SunLocked
                && Clock.TryStart(PhaseArmor.WornBy(Player), EquippedDuration, recovery, usesVeil))
                Transition(true);
        }

        if (Clock.Active)
        {
            // Общий шанс крита суммируется с другими бонусами. 10% + 50 п. п. = 60%.
            // Игра пересчитывает характеристики каждый тик, вручную вычитать бонус при выходе не нужно.
            Player.GetCritChance(DamageClass.Generic) += PhaseRules.CritBonusPoints;
            // Обнуляем гравитацию и сбрасываем высоту падения для безопасного перехода.
            Player.noFallDmg = true;
            Player.gravity = 0f;
            Player.fallStart = Player.fallStart2 = (int)(Player.position.Y / 16f);
        }

        // Добавляем строку к существующему сет-бонусу. Сами статы брони остаются прежними.
        if (EquippedDuration > 0 && !Main.dedServ && Player.whoAmI == Main.myPlayer && Main.playerInventory)
        {
            var keys = PhaseRules.ActivateKey.GetAssignedKeys();
            string key = keys.Count == 0 ? Language.GetTextValue($"Mods.{Mod.Name}.Phase.Unbound")
                : string.Join(" / ", keys);
            string extra = Language.GetTextValue($"Mods.{Mod.Name}.Phase.Bonus", key,
                (EquippedDuration / 60f).ToString("0.##"), (recovery / 60f).ToString("0.##"),
                PhaseRules.TransparencyPercent, PhaseRules.CritBonusPoints, PhaseRules.SpeedBonusPercent);
            Player.setBonus = string.IsNullOrEmpty(Player.setBonus) ? extra : Player.setBonus + "\n" + extra;
        }
    }

    // В ранней сборке 0.3.15 у RelicPlayer ещё нет бонуса скорости духа.
    // Проверяем наличие свойства один раз при загрузке типа. В игровом цикле
    // вызываем готовую функцию, чтобы не искать свойство на каждом тике.
    private static readonly Func<RelicPlayer, int> ReadSpiritBonus = BindSpiritBonus();

    private static Func<RelicPlayer, int> BindSpiritBonus()
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var getter = typeof(RelicPlayer).GetProperty("SpiritSpeedPercent", flags)?.GetGetMethod(true);
        if (getter?.ReturnType == typeof(int) && getter.GetParameters().Length == 0)
            return getter.CreateDelegate<Func<RelicPlayer, int>>();

        // Без этой ветки реликвий остаётся обычная скорость из PhaseRules.
        return static _ => 0;
    }

    // Читаем текущий бонус конкретного игрока. Снятие подвески или щита
    // сразу меняет скорость по обеим осям. Правила суммирования остаются в RelicPlayer.
    private float SpiritMovementMultiplier => PhaseRules.SpeedMultiplier *
        (1f + ReadSpiritBonus(Player.GetModPlayer<RelicPlayer>()) / 100f);

    // Игра уже учла ботинки и остальные модификаторы. Масштабируем итоговые
    // пределы бега и разгон один раз за тик. Текущую скорость каждый кадр не умножаем.
    public override void PostUpdateRunSpeeds()
    {
        if (!Clock.Active) return;
        float multiplier = SpiritMovementMultiplier;
        Player.maxRunSpeed *= multiplier;
        Player.accRunSpeed *= multiplier;
        Player.runAcceleration *= multiplier;
        Player.runSlowdown *= multiplier;
    }

    // Перед перемещением гасим ускорение. gravDir учитывает перевёрнутую гравитацию.
    public override void PreUpdateMovement()
    {
        if (!Clock.Active) return;
        Player.gravity = 0f;
        // Гасим падение. Без клавиш игрок зависает, горизонтальное управление сохраняется.
        int direction = (Player.controlDown ? 1 : 0) - (Player.controlUp ? 1 : 0);
        Player.velocity.Y = PhaseRules.BaseVerticalSpeed * SpiritMovementMultiplier * direction * Player.gravDir;
        Player.fallStart = Player.fallStart2 = (int)(Player.position.Y / 16f);
    }

    // Перехватываем обычные попадания, пока таймер активен.
    public override bool ImmuneTo(PlayerDeathReason damageSource, int cooldownCounter, bool dodgeable)
        => Clock.Active;

    // Останавливаем отрицательную регенерацию и накопленный периодический урон.
    public override void UpdateLifeRegen()
    {
        if (!Clock.Active) return;
        Player.lifeRegen = Math.Max(0, Player.lifeRegen);
        Player.lifeRegenCount = Math.Max(0, Player.lifeRegenCount);
    }

    // Вампиризм рапиры действует только у владельца в активной форме духа.
    // Учитываем запрет вампиризма от Лунного лорда и снятие комплекта брони.
    internal void HealFromRapier(int damageDone)
    {
        if (!Clock.Active || EquippedDuration <= 0 || Player.whoAmI != Main.myPlayer
            || !Player.active || Player.dead || Player.ghost || Player.moonLeech || damageDone <= 0)
            return;

        // Два удара по 10 урона при 5% вернут 1 HP. Излишки сверх максимума
        // не сохраняем. Само лечение и зелёную цифру показывает игра.
        int missing = Math.Max(0, Player.statLifeMax2 - Player.statLife);
        decimal total = rapierHealRemainder + damageDone * SlimeArms.SlimeTuning.RapierLifeSteal;
        total = Math.Clamp(total, 0m, (decimal)missing);
        int amount = (int)total;
        rapierHealRemainder = total - amount;
        if (amount <= 0) return;
        Player.Heal(amount);
        protectedLife = Math.Max(protectedLife, Player.statLife);
    }

    // Некоторые эффекты меняют здоровье напрямую, минуя обычные удары.
    private void ProtectLife()
    {
        int floor = Math.Min(protectedLife, Player.statLifeMax2);
        Player.statLife = Math.Max(Player.statLife, Math.Max(1, floor));
        protectedLife = Player.statLife;
    }

    // Защищаем от смертельного списания здоровья напрямую и отключаем эффекты смерти.
    public override bool PreKill(double damage, int hitDirection, bool pvp, ref bool playSound,
        ref bool genDust, ref PlayerDeathReason damageSource)
    {
        if (!Clock.Active) return true;
        ProtectLife();
        playSound = genDust = false;
        return false;
    }

    // В конце тика проверяем запас здоровья и создаём частицы на клиенте.
    public override void PostUpdate()
    {
        if (!Clock.Active) return;
        ProtectLife();
        if (!Main.dedServ) PhaseEffects.Drift(Player);
    }

    // Меняем только рисунок персонажа в мире. Портрет в интерфейсе остаётся обычным.
    public override void TransformDrawData(ref PlayerDrawSet drawInfo)
    {
        if (!Clock.Active || drawInfo.headOnlyRender) return;
        // Умножаем RGB и альфу вместе, чтобы сохранить оттенки брони и её свечения.
        // Эффекты зелий и других модов остаются независимыми от нашей фазы.
        var cache = drawInfo.DrawDataCache;
        for (int i = 0; i < cache.Count; ++i)
        {
            // DrawData — структура. Меняем копию и записываем её обратно в список слоёв.
            DrawData d = cache[i];
            // У реликвий свои маски и своя прозрачность. Обычная броня затухает как раньше.
            if (RelicArt.IsGear(d.texture)) continue;
            d.color *= PhaseRules.Opacity;
            cache[i] = d;
        }
    }

    // Единая точка входа и выхода. Здесь запускаются вспышка, звук и отправка состояния.
    private void Transition(bool entering)
    {
        // Не переносим дробное лечение между активациями формы.
        rapierHealRemainder = 0m;
        if (entering)
        {
            protectedLife = Math.Max(1, Player.statLife);
            Player.velocity.Y = 0;
            Player.fallStart = Player.fallStart2 = (int)(Player.position.Y / 16f);
        }
        else
        {
            protectedLife = 0;
            Player.fallStart = Player.fallStart2 = (int)(Player.position.Y / 16f);
        }

        if (!Main.dedServ && !Player.dead && !Player.ghost)
        {
            // У Вуали вместо большой вспышки остаётся один короткий силуэт.
            bool softExit = !entering && Player.GetModPlayer<RelicPlayer>().VeilLeft;
            BurstLeft = softExit ? 0 : PhaseEffects.BurstTicks;
            BurstCenter = Player.Center;
            Entering = entering;
            PhaseEffects.Burst(Player, entering, softExit);
        }
        PhaseNetwork.SendState(this);
    }

    // При подключении игрока передаём ему текущее состояние фазы.
    public override void SyncPlayer(int toWho, int fromWho, bool newPlayer)
    {
        if (Main.netMode == NetmodeID.Server) PhaseNetwork.SendState(this, toWho);
    }

    // Повторный пакет с тем же состоянием не должен запускать вторую вспышку.
    internal void Receive(BinaryReader reader)
    {
        bool wasActive = Clock.Active;
        Clock.Read(reader);
        // Запоздалое подтверждение старого сета не возвращает форму после переодевания.
        if (Clock.Active && ChecksArmor && PhaseArmor.WornBy(Player) != Clock.Armor)
            Clock.Stop();
        if (Clock.Active != wasActive) Transition(Clock.Active);
    }

    // В одиночной игре перезаход сохраняет оставшийся откат, но не неуязвимость.
    public override void SaveData(TagCompound tag)
    {
        int left = Clock.Active ? Clock.Cooldown : Clock.CooldownLeft;
        if (left > 0) tag["PhaseCooldown"] = left;
    }

    // При загрузке восстанавливаем только оставшийся откат в тиках.
    public override void LoadData(TagCompound tag) => Clock.RestoreCooldown(tag.GetInt("PhaseCooldown"));

    // Сбрасываем незавершённое нажатие и следы эффекта после смены мира.
    public override void OnEnterWorld()
    {
        if (Clock.Active) Clock.Stop();
        requested = false;
        BurstLeft = 0;
        // При сетевом входе состояние присылает сервер.
        if (Main.netMode == NetmodeID.MultiplayerClient) Clock.RestoreCooldown(0);
    }
}

using System;
using System.IO;

namespace gegwdwdw;

// Состояния таймера — готовность, действие и восстановление. Все значения хранятся в тиках.

// Во время фазы откат ещё не тикает. При смене сета остаток фазы сгорает.
public sealed class PhaseClock
{
    // Оставшееся время действия и восстановления. Одновременно положительным бывает только одно.
    public int ActiveLeft { get; private set; }
    public int CooldownLeft { get; private set; }
    // Полные интервалы нужны для расчёта ширины полосы интерфейса.
    public int Duration { get; private set; }
    public int Cooldown { get; private set; }
    // Снимок экипировки в момент входа позволяет обнаружить смену брони.
    public PhaseArmor Armor { get; private set; }
    // Эти флаги управляют критом, защитой, прозрачностью и доступностью кнопки.
    public bool Active => ActiveLeft > 0;
    public bool Ready => !Active && CooldownLeft == 0;

    // Начинаем с полными таймерами. Настройки фиксируются на весь цикл.
    public bool TryStart(PhaseArmor armor, int duration)
        => TryStart(armor, duration, PhaseRules.GlobalCooldownTicks, false);

    // Для комплекта с Вуалью фиксируем границу сокращения при запуске.
    // Без её ветви сохраняем настройки сервера и исходную механику рапиры.
    private int elapsed, baseRecovery;
    internal bool TryStart(PhaseArmor armor, int duration, int recovery, bool usesVeil)
    {
        if (!Ready || !armor.Complete || duration <= 0) return false;
        Armor = armor;
        elapsed = 0;
        baseRecovery = usesVeil ? PhaseRules.GlobalCooldownTicks : 0;
        int extension = usesVeil ? RelicBalance.MaxExtension : 0;
        ActiveLeft = Duration = Math.Min(duration, 1800 + extension);
        Cooldown = Math.Clamp(recovery, 1, 10800);
        return true;
    }

    // Повторный вызов не продлевает уже идущий откат.
    public void Stop()
    {
        if (!Active) return;
        ActiveLeft = 0;
        // При снятии комплекта учитываем только реально прошедшее время фазы.
        Cooldown = Math.Max(Cooldown, Math.Min(baseRecovery, RelicBalance.MinInterval - elapsed));
        CooldownLeft = Cooldown;
    }

    // Один вызов на игровой тик. В момент окончания фазы сохраняем весь первый тик отката.
    public void Tick()
    {
        if (Active || CooldownLeft > 0) elapsed++;
        if (ActiveLeft == 1) Stop();
        else if (Active) ActiveLeft--;
        else if (CooldownLeft > 0) CooldownLeft--;
    }

    // Маятник возвращает время только в пределах своего лимита.
    // Этот бюджет рассчитывается на сервере. Правила самой рапиры от него не зависят.
    internal int RefundBudget => Active ? 0 :
        Math.Max(0, CooldownLeft - Math.Max(0, RelicBalance.MinInterval - elapsed));

    internal void Shorten(int amount) => CooldownLeft -= Math.Clamp(amount, 0, RefundBudget);

    // Рапира сокращает только уже начавшийся откат. Во время действия
    // режима и после восстановления удары не меняют таймеры.
    internal bool ApplyRapierHit()
    {
        if (Active || CooldownLeft <= 0) return false;
        // Если осталось меньше одного бонуса, режим сразу становится доступен.
        CooldownLeft = Math.Max(0, CooldownLeft - SlimeArms.SlimeTuning.ReduceTicks);
        return true;
    }

    // При входе в мир не восстанавливаем активную фазу из сохранения.
    public void RestoreCooldown(int left)
    {
        elapsed = baseRecovery = 0;
        ActiveLeft = Duration = 0;
        Cooldown = Math.Clamp(PhaseRules.GlobalCooldownTicks, 1, 10800);
        CooldownLeft = Math.Clamp(left, 0, 10800);
        Cooldown = Math.Max(Cooldown, CooldownLeft);
        Armor = default;
    }

    // Отправляем четыре коротких счётчика, затем три ID. Порядок совпадает с Read.
    internal void Write(BinaryWriter w)
    {
        w.Write((ushort)ActiveLeft);
        w.Write((ushort)Duration);
        w.Write((ushort)CooldownLeft);
        w.Write((ushort)Cooldown);
        w.Write(Armor.Head);
        w.Write(Armor.Body);
        w.Write(Armor.Legs);
    }

    // Клиент читает данные сервера в том же порядке и тех же типах.
    internal void Read(BinaryReader r)
    {
        ActiveLeft = r.ReadUInt16();
        Duration = r.ReadUInt16();
        // Бюджет возврата авторитетен на сервере. Формат снимка фазы из main не меняем.
        elapsed = Math.Max(0, Duration - ActiveLeft);
        baseRecovery = 0;
        CooldownLeft = r.ReadUInt16();
        Cooldown = r.ReadUInt16();
        Armor = new PhaseArmor(r.ReadInt32(), r.ReadInt32(), r.ReadInt32());
    }
}

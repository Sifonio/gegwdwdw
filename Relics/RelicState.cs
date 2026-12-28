using System;
using static gegwdwdw.RelicBalance;

namespace gegwdwdw;

// Все накопления принадлежат конкретному игроку. Снятие предмета не обнуляет внутренний откат.
internal sealed class RelicState
{
    internal int Heart, HeartLock, HeartFlash, LensLock, CrossoutLock;
    internal int Witnesses, VerdictLock, EyeLock, DiveLock;
    internal int EchoLeft, EscapeLeft, BorrowLeft, BorrowLock, Refunded;
    internal int LastTarget = -1;
    private bool training;

    // Поколение позволяет отличить нового NPC, даже если его номер в массиве повторился.
    internal struct Entry
    {
        internal int Count, Left, Generation, ReturnLeft;
        // Ссылка живёт только пока действует запись именно этой цели.
        internal RelicStrike Verdict;
    }
    internal readonly Entry[] Book;
    // Размер равен числу слотов мира. Не создаём новые массивы при смене цели.
    internal RelicState(int targets) => Book = new Entry[targets];

    // Счётчик остаётся на нуле до следующего запуска.
    private static void Tick(ref int n) { if (n > 0) n--; }

    // Вызывается один раз в игровой тик. Время истекает и у последней атакованной цели.
    internal void Advance()
    {
        Tick(ref HeartLock); Tick(ref HeartFlash); Tick(ref LensLock);
        Tick(ref CrossoutLock); Tick(ref EyeLock); Tick(ref VerdictLock); Tick(ref DiveLock);
        Tick(ref WardRise); Tick(ref WardFade); Tick(ref EscapeLeft);
        Tick(ref EchoLeft); Tick(ref BorrowLeft); Tick(ref BorrowLock);
        if (LastTarget < 0) return;
        bool any = false;
        for (int i = 0; i < Book.Length; i++)
        {
            ref Entry line = ref Book[i];
            if (line.Count == 0) continue;
            // Даже если игрок пропустил кадр, спуск занимает ровно десять тиков.
            Tick(ref line.ReturnLeft);
            if (line.Verdict != null && (!line.Verdict.Projectile.active
                || line.Verdict.Projectile.ModProjectile != line.Verdict))
            {
                line.Verdict = null;
                line.ReturnLeft = CrownMark.ReturnTicks;
            }
            if (--line.Left <= 0) line = default;
            else any = true;
        }
        if (!any) LastTarget = -1;
    }

    // При снятии книги удаляем её записи со всех врагов.
    internal void CloseBook()
    {
        if (LastTarget >= 0) Array.Clear(Book);
        LastTarget = -1;
    }

    // Тренировка даёт те же удары и визуальные эффекты. Готовить суд на манекене
    // перед боем с боссом нельзя. Действующие перезарядки при переходе сохраняются.
    internal void SelectArena(bool dummy)
    {
        if (training == dummy) return;
        training = dummy;
        Heart = Witnesses = 0;
        CloseBook();
    }

    // Во время перезарядки можно подготовить серию. Завершающий удар нужен после отката.
    internal bool Pulse(int rank)
    {
        int hits = Hits(rank);
        if (Heart < hits - 1) { Heart++; return false; }
        if (HeartLock != 0) return false;
        Heart = 0;
        HeartLock = HeartDelay(rank);
        if (rank == 4) HeartFlash = HeartFrames;
        return true;
    }

    // Состояния 0..11 показывают прогресс, 12 — ровно один готовый щит.
    // Два коротких таймера служат только для появления и рассеивания оболочки.
    internal int WardHits { get; private set; }
    internal int WardRise, WardFade;
    internal bool WardReady => WardHits == WardGoal;

    internal void SetWardHits(int hits)
    {
        hits = Math.Clamp(hits, 0, WardGoal);
        if (hits == WardHits) return;
        if (hits == WardGoal)
        {
            WardRise = WardTransition;
            WardFade = 0;
        }
        else if (WardReady)
        {
            WardRise = 0;
            WardFade = WardTransition;
        }
        WardHits = hits;
    }

    internal void ClearWard()
    {
        WardHits = WardRise = WardFade = 0;
    }

    // Вызывается только на критическом ударе. После одного залпа действует общий откат.
    internal bool Refract(int rank)
    {
        if (LensLock != 0) return false;
        LensLock = LensDelay(rank);
        return true;
    }

    // Метки усиливают следующие удары по этому же противнику. У Короны три метки
    // остаются на цели, пока игрок попадает по ней хотя бы раз в четыре секунды.
    internal bool WriteName(int slot, int generation, bool critical, int rank)
    {
        LastTarget = slot;
        ref Entry line = ref Book[slot];
        if (line.Generation != generation) line = new Entry { Generation = generation };
        line.Left = Memory;
        if (line.Count == Letters && rank < 5 && CrossoutLock == 0)
        {
            CrossoutLock = CrossoutDelay(rank);
            line = default;
            return true;
        }
        line.Count = Math.Min(Letters, line.Count + (critical && rank >= 2 ? 2 : 1));
        return false;
    }

    // Одна атака по толпе даёт максимум одного свидетеля за полсекунды.
    // Седьмое попадание уже выпускает разрезы. На откате заряды не набираются.
    internal bool Witness()
    {
        if (VerdictLock > 0 || EyeLock > 0) return false;
        EyeLock = EyeInterval;
        if (++Witnesses < Eyes) return false;
        Witnesses = 0;
        VerdictLock = VerdictDelay;
        return true;
    }

    // Окно открывается при естественном завершении режима в Маятнике.
    internal void StartBorrowing()
    {
        BorrowLeft = DebtWindow;
        BorrowLock = Refunded = 0;
    }

    // Длительность назначает сервер. Даже несколько атак в один тик не обходят лимит.
    internal int Borrow(int available)
    {
        if (BorrowLeft == 0 || BorrowLock != 0) return 0;
        int ticks = Math.Min(available, Math.Min(Refund, RefundCap - Refunded));
        if (ticks <= 0) return 0;
        BorrowLock = DebtInterval;
        Refunded += ticks;
        return ticks;
    }
}

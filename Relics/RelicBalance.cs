using System;

namespace gegwdwdw;

// Номер в этом списке совпадает с префиксом папки в Relics/Art. Ноль оставлен для пустого слота.
// В сетевых пакетах передаются счётчики, а не значения этого перечисления.
internal enum Relic
{
    None = 0,                    // Пустой слот
    HollowHeart = 1,             // Сердце трухлявого пня
    SilentClapper = 4,           // Язык немого колокола
    MourningVeil = 5,            // Траурная вуаль
    GlassOculus = 6,             // Око стеклянной моли
    ErasedLedger = 7,            // Книга вычеркнутых имён
    TemplePendulum = 9,          // Маятник затонувшего храма
    AbsentCrown = 10,            // Корона отсутствующего бога
    ProcessionWings = 11,        // Крылья последней процессии
    GlassPupil = 15,             // Стеклянный зрачок
    LostPage = 16,               // Потерянная страница
    RustClapper = 18,            // Ржавый язычок
    BarkSplinter = 19,           // Осколок коры
    SpiritQuill = 21,            // Духовное перо
    ShadowScrap = 22,            // Обрывок тени
    PulseRoot = 24,              // Пульсирующий корень
    PrismLens = 25,              // Призматическая линза
    DeadDiary = 26,              // Дневник умершего
    LostShroud = 27,             // Саван заблудшего
    StillBell = 28,              // Колокол безмолвия
    BellShell = 29,              // Корпус звонаря
    WispPendant = 30,            // Подвеска вольного духа
    WispShield = 31              // Щит вольного духа
}

// Пустые номера сохранены для совместимости со старыми путями графики.
internal enum Branch { Pulse, Glass, Book, Veil, Bell, Crown, Pendulum, Flight, Page, Clapper, Gale }

// Единая таблица характеристик для мода и проверок. Время в тиках, расстояния в пикселях.
internal static class RelicBalance
{
    // Длина массива равна наибольшему ID + 1. Пропущенные номера не сдвигают папки оставшихся предметов.
    // Щит занимает последний бит int. Проверки масок используют != 0, поэтому знак не мешает.
    // Для следующего номера после 31 потребуется расширить маски в RelicPlayer и Select.
    internal const int Slots = (int)Relic.WispShield + 1;
    // Damage и Speed задаются долями, Crit — процентными пунктами. Flat прибавляется
    // к урону оружия после умножения, поэтому даже стилет с 8 урона получает целую единицу.
    internal readonly record struct Bonus(float Damage = 0, int Crit = 0, float Speed = 0,
        int Pierce = 0, int Flat = 0, int Defense = 0);
    // Вещи одной ветви не суммируются. Ранг 1 или 2 — находка, 3 — улучшение, 4 и 5 — старшие ступени.
    // SpiritSpeedPercent относится только к перемещению в активной фазе.
    // Держим его отдельно от Stats.Speed, который ускоряет атаки оружием Spirit.
    internal readonly record struct Node(Branch Family, int Rank, Bonus Stats, int SpiritSpeedPercent = 0);
    // Постоянные свойства работают вне Режима Духа и без комплекта брони.
    internal static Node Info(Relic id) => id switch
    {
        Relic.BarkSplinter   => new(Branch.Pulse, 2, new(Flat: 1)),
        Relic.PulseRoot      => new(Branch.Pulse, 3, new(Flat: 2)),
        Relic.HollowHeart    => new(Branch.Pulse, 4, new(Damage: .05f, Flat: 3)),
        Relic.GlassPupil     => new(Branch.Glass, 1, new(Crit: 5)),
        Relic.PrismLens      => new(Branch.Glass, 3, new(Crit: 7)),
        Relic.GlassOculus    => new(Branch.Glass, 4, new(Crit: 9)),
        Relic.LostPage       => new(Branch.Page, 1, new(Damage: .05f, Pierce: 2)),
        Relic.SpiritQuill    => new(Branch.Book, 1, default),
        Relic.DeadDiary      => new(Branch.Book, 3, new(Damage: .06f, Pierce: 6)),
        Relic.ErasedLedger   => new(Branch.Book, 4, new(Damage: .07f, Pierce: 10)),
        Relic.ShadowScrap    => new(Branch.Veil, 2, new(Damage: .05f, Defense: 2)),
        Relic.LostShroud     => new(Branch.Veil, 3, new(Damage: .07f, Defense: 4)),
        Relic.MourningVeil   => new(Branch.Veil, 4, new(Damage: .09f, Defense: 6)),
        Relic.RustClapper    => new(Branch.Clapper, 1, new(Speed: .03f)),
        Relic.BellShell      => new(Branch.Bell, 2, default),
        Relic.StillBell      => new(Branch.Bell, 3, new(Speed: .06f)),
        Relic.SilentClapper  => new(Branch.Bell, 4, new(Speed: .08f)),
        Relic.AbsentCrown    => new(Branch.Crown, 5, new(Damage: .10f, Crit: 7, Pierce: 10)),
        Relic.TemplePendulum => new(Branch.Pendulum, 5, new(Damage: .10f, Speed: .10f, Defense: 8)),
        Relic.ProcessionWings => new(Branch.Flight, 5, new(Damage: .10f)),
        // Один и тот же камень даёт +50% в обоих предметах. Select выбирает щит
        // при совместном ношении, поэтому ускорение применяется один раз.
        // Шесть единиц защиты уже учтены в Item.defense самого щита.
        Relic.WispPendant    => new(Branch.Gale, 2, default, SpiritSpeedPercent: 50),
        Relic.WispShield     => new(Branch.Gale, 3, default, SpiritSpeedPercent: 50),
        _ => default
    };

    // Единственный победитель в каждой ветви. Две финальные вещи охватывают разные ветви.
    internal static Relic Select(int mask, Branch family)
    {
        if (family is Branch.Pulse or Branch.Glass or Branch.Book or Branch.Page && (mask & 1 << (int)Relic.AbsentCrown) != 0)
            return Relic.AbsentCrown;
        if (family is Branch.Veil or Branch.Bell or Branch.Clapper && (mask & 1 << (int)Relic.TemplePendulum) != 0)
            return Relic.TemplePendulum;
        Relic best = Relic.None;
        for (int i = 1; i < Slots; i++)
        {
            if ((mask & (1 << i)) == 0) continue;
            var node = Info((Relic)i);
            // Базовые части можно носить вместе. Старшая ступень заменяет обе части своей пары.
            bool matches = node.Family == family ||
                (family == Branch.Page && node.Family == Branch.Book && node.Rank >= 3) ||
                (family == Branch.Clapper && node.Family == Branch.Bell && node.Rank >= 3);
            if (matches && node.Rank > Info(best).Rank) best = (Relic)i;
        }
        return best;
    }

    // Корона (ранг 5) объединяет три ветви и семь разрезов. Для её параллельных атак
    // заданы свои коэффициенты, иначе один слот почти удваивает урон по одиночной цели.
    // Серия не зависит от того, меняет ли игрок цель. Сердце усиливает сгусток Корня.
    internal static int Hits(int r) => r is 2 or 5 ? 4 : 3;
    // Все доли от удара берём до защиты и до удвоения критом. Второго крита нет.
    internal static float Spark(int r) => r switch { 2 => .20f, 3 => .25f, 4 or 5 => .30f, _ => 0 };
    internal static int HeartDelay(int r) => r switch { 2 => 90, 3 => 75, 4 => 60, 5 => 45, _ => 0 };
    // Урон уже состоявшегося критического удара оружия. Сила и шанс крита раздельны.
    internal static float CritPower(int r) => r switch { >= 4 => 1.10f, 3 => 1.05f, _ => 1 };
    // Каждый крит при готовой линзе даёт один залп, все осколки могут поразить босса.
    internal static int Pieces(int r) => r switch { 1 => 1, 3 => 2, _ => 3 };
    // Урон одного осколка. Рост числа осколков повышает суммарный урон залпа.
    internal static float Shard(int r) => r == 5 ? .20f : .30f;
    internal static int LensDelay(int r) => r switch { 1 => 180, 3 => 150, 4 => 120, 5 => 90, _ => 0 };
    // Пока метки держатся на враге, они усиливают следующее попадание оружия по нему.
    internal static float Mark(int r) => r switch { 1 => .01f, 3 => .02f, 4 => .04f, 5 => .03f, _ => 0 };
    // Обычная книга расходует три отметки. У Короны они держатся до перерыва в атаке.
    internal static float Crossout(int r) => r switch { 1 => .15f, 3 => .20f, 4 => .30f, _ => 0 };
    internal static int CrossoutDelay(int r) => r switch { 1 => 180, 3 => 150, 4 => 120, _ => 0 };
    // Оболочка защищает от одного удара. Ржавый язычок по-прежнему даёт только скорость.
    internal const int WardGoal = 12, WardTransition = 10;
    internal static float WardReduction(int r) => r switch { 2 => .15f, 3 => .20f, 4 or 5 => .25f, _ => 0 };
    // Выход из режима. Понижение приоритета цели одинаково для всех ступеней.
    internal const int EscapeTicks = 180, ShadowTicks = 60, AggroReduction = 400;
    internal static int EscapePercent(int r) => r switch { 2 => 20, 3 => 25, 4 => 30, 5 => 35, _ => 0 };
    // Бонус и время действия фиксируются по той же ступени, что была при входе.
    internal static float EchoPower(int r) => r switch { 2 => .08f, 3 => .10f, 4 => .12f, 5 => .15f, _ => 0 };
    internal static int EchoWindow(int r) => r switch { 2 => 150, 3 => 210, 4 => 270, 5 => DebtWindow, _ => 0 };
    internal const int HeartFrames = 24;
    // После крита есть короткая подготовка залпа. Линза за это время следует за целью.
    internal const int LensWait = 12, ShardCap = 3;
    // Каждое попадание обновляет память о конкретной цели. Значки пропадают через четыре секунды.
    internal const int Letters = 3, Memory = 240;
    // Ускорение восстановления доступно только за попадания по врагам после выхода.
    // На манекене проверяются атаки и счётчики, но бесплатного возврата времени нет.
    internal const int DebtWindow = 300, DebtInterval = 45, Refund = 30, RefundCap = 180;
    internal const int MinInterval = 720, MaxExtension = 120;
    // Дополнительная длительность Режима Духа в тиках для выбранного ранга Вуали.
    internal static int Extension(int r) => r switch { 3 => 60, 4 => 90, 5 => MaxExtension, _ => 0 };
    // Сокращаем откат с округлением вверх. Между двумя активациями остаётся минимум MinInterval тиков.
    internal static int Recovery(int basic, int duration, int rank)
    {
        int percent = rank switch { 2 => 4, 3 => 6, 4 => 10, 5 => 15, _ => 0 };
        // Если хост уже выставил короткий откат, надевание реликвии его не увеличит.
        int discounted = Math.Max(1, (basic * (100 - percent) + 99) / 100);
        return Math.Min(basic, Math.Max(MinInterval - duration, discounted));
    }

    // Седьмое зачтённое попадание запускает суд. Откат идёт с начала серии, а не с последнего разреза.
    internal const int Eyes = 7, EyeInterval = 30, VerdictWait = 36, SlashInterval = 5, VerdictDelay = 480;
    internal const int LastSlash = VerdictWait + (Eyes - 1) * SlashInterval;
    internal const float SlashDamage = .30f;

    // Крылья. Терминальная скорость для заряда проверяется с учётом знака гравитации.
    internal const int FlightTicks = 270, DiveHeight = 18 * 16, DiveRadius = 8 * 16;
    internal const int DiveDamage = 260, DiveDelay = 360;
    internal const float FlightSpeed = 11.5f, FlightAccel = 2.8f, AirSpeed = .12f;
    internal const float AirAttackSpeed = .08f;
    internal const float AirControl = 1.35f, RecoveryPart = .25f, SpiritFlightDamage = .15f, DiveSpeed = 7f;

    // Эти условия используют как реальные снаряды и движение, так и граничные тесты.
    internal static bool SlashAt(int age) =>
        age >= VerdictWait && age <= LastSlash && (age - VerdictWait) % SlashInterval == 0;
    // Для удара нужны непрерывное удержание вниз, достаточная скорость и пройденная высота.
    internal static bool CanDive(float distance, bool fast, bool held, bool down) =>
        fast && held && down && distance > DiveHeight;

    // Нижний предел спасает от округления до нуля на стартовом оружии.
    internal static int Portion(int source, float multiplier) => Math.Max(1, (int)MathF.Round(source * multiplier));
}

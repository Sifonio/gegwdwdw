namespace gegwdwdw.MarshSpirits;

// БАЛАНС СТЕКЛОКРЫЛА. Начни с этого файла, если хочешь изменить сложность.
// После правок выбери Build + Reload. В одиночной игре вызови моль через /marshtest 5.
// Один тайл = 16 пикселей. 60 тиков = 1 секунда. Суффикс f означает дробное число.
//
// Порядок атаки в Night.cs
//   Seek   — моль выбирает высоту над игроком.
//   Wind   — с первого кадра моль запоминает место у ног игрока. Кристаллы растут.
//   Rest   — моль уже выпустила иглы. Ими управляет MarshStrike.cs.
//
// Каждый параметр меняет одну сторону боя. Для первой пробы меняй по одному числу.
internal static class GlasswingBalance
{
    // Игрок может уходить с первого кадра замаха. Точка отмечена голубой искрой.
    // Моль не читает скорость игрока и никогда не меняет точку во время атаки.
    internal const int ChargeTicks = 48;    // 0,8 с предупреждения до залпа. Должно быть больше нуля.
    internal const int RecoveryTicks = 80;  // Передышка после залпа. Потом ещё минимум 32 тика подлёта.
    internal const int PairGapTicks = 36;   // Задержка до начала замаха второй моли после первого залпа.

    // Где и как расходятся иглы. Вся дуга проходит высоко над головой.
    // Боковое движение заканчивается до входа в полосу высотой с игрока на ровной земле.
    internal const int CenterTurnTicks = 18; // Время выхода средней иглы на вертикаль.
    internal const int SideTurnTicks = 28;   // За это время боковые иглы успевают описать дугу.
    internal const float BendPixels = 30f;    // Ширина изгиба наверху, вдали от персонажа.
    internal const float SideOffsetPixels = 8f; // Внизу иглы падают в центре и в половине тайла по бокам.
    internal const float MaxFallSpeed = 7f;  // Ограничение скорости падения в пикселях за тик.
    internal const float FlightSpeed = 4.8f; // Скорость поиска позиции до замаха.

    // Характеристики. Контакт и снаряды настраиваются отдельно.
    // Игра применит защиту игрока, разброс урона и коэффициенты сложности.
    internal const int Health = 385;
    internal const int Defense = 19;
    internal const int ContactDamage = 55;
    internal const int NeedleNormal = 29; // Входные числа для GetAttackDamage_ForProjectiles.
    internal const int NeedleExpert = 25;
}

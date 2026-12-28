namespace gegwdwdw.SlimeArms;

// Общие параметры. В секунде 60 тиков, в одном блоке 16 пикселей.
// Damage — базовый призрачный урон до бонусов брони, Ticks — время одного удара.
// Push — отбрасывание, Bars и Slime — расход слитков одного вида и Духовной слизи.
internal readonly record struct SlimeStats(int Damage, int Ticks, float Push, int Bars, int Slime);

internal static class SlimeTuning
{
    // По одной строке на оружие. Порядок чисел задан выше в SlimeStats.
    internal static readonly SlimeStats Knife = new(28, 24, 2.5f, 6, 8);
    internal static readonly SlimeStats Clot = new(44, 28, 3.5f, 4, 12);
    internal static readonly SlimeStats Rapier = new(48, 18, 2f, 10, 5);

    internal const int SellSilver = 25; // Цена продажи любого оружия серии.

    // Разрыв ветра. Обе границы задаются ПЕРЕД игроком и зеркалятся при повороте.
    internal const float NearTip = 27f; // Ближняя точка острия от центра героя.
    internal const float FarTip = 63f; // Дальняя точка острия по горизонтали.
    internal const float KnifeBow = 8f; // Высота узкого овала, по которому идёт взмах.
    internal const float KnifeLength = 37f; // Длина исходного рисунка в пикселях.
    internal const float KnifeWidth = 9f; // Толщина линии попадания клинка.
    internal const int RiftCount = 3; // Разломов в очереди, минимум один.
    internal const float RiftDamage = .75f; // Доля урона кинжала на один разлом.
    internal const int RiftFrames = 40; // Число кадров по вертикали в AirFissure.png.
    internal const int RiftLife = 40; // В тиках. При 40 каждый кадр виден один тик.
    internal const float RiftSpeed = 280f / RiftLife; // Полный полёт на 15 блоков.
    internal const int RiftSize = 20; // Сторона области попадания разлома.

    // Поглощающий сгусток. Clot.Ticks выше задаёт паузу урона по одной цели.
    internal const int InflateTicks = 12; // 0,2 с до полного размера, один раз за нажатие.
    internal const int BobTicks = 90; // 1,5 с на полный цикл плавного покачивания.
    internal const float ClotAngle = .125f; // Отклонение от прицела примерно на 7 градусов.
    internal const float ClotReach = 187.2f; // 144 × 1,30 = 11,7 блока от центра до края духа.
    internal const float HeadScale = 3f; // Голова 138 × 78 пикселей. Для прежних 92 × 52 верни 2f.
    internal const float NeckWidth = 18f; // Ширина у основания духа в пикселях.

    // Рапира. Два встречных взмаха, затем двойной росчерк со схождением копий.
    // Дальность часов и число копий меняют только анимацию. Урон наносит клинок.
    // Множитель расстояния от центра героя до острия во всех трёх ударах.
    // 1 — прежняя дальность, 1,5 — на 50% дальше. Ширина удара не меняется.
    internal const float RapierReachScale = 1.5f;
    internal const float DialDistance = 49f * RapierReachScale; // Часы следуют за дугой клинка.
    internal const float DialRadius = 24f; // Радиус в финале серии, пиксели.
    internal const int EchoCount = 6; // Число призрачных рапир на циферблате.
    internal const int ComboPause = 48; // Пауза после взмаха до сброса серии в тиках.
    internal const float HalfArc = 1.36f; // Половина взмаха в радианах.
    internal const float RapierLength = 52f; // Длина исходного спрайта от рукояти до кончика.
    internal const float RapierWidth = 6f; // Толщина режущей части.

    // Бонусы рапиры. Меняй только эти два числа, сохраняя точку и суффикс m.
    // Во время отката — сколько секунд снимает одно попадание по врагу.
    internal const decimal RapierCooldownSeconds = 0.25m;
    // В форме духа — доля фактического урона, возвращаемая в виде здоровья.
    // 0.05m = 5%, 0.10m = 10%, 0m отключает вампиризм.
    internal const decimal RapierLifeSteal = 0.05m;

    // Переводим секунды в ближайшее целое число тиков. 0,25 с = 15 тиков.
    internal static readonly int ReduceTicks = System.Math.Max(0, (int)(RapierCooldownSeconds * 60m + 0.5m));

    // Анимация головы сгустка. Один кадр на тик, полный оборот за 1,5 с.
    internal const int HeadFrames = 90; // Число кадров по вертикали в ClotWisp.png.
    internal const int HeadFlashTicks = 8; // Затухание блика при попадании.
}

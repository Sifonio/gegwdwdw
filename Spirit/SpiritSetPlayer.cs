using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace gegwdwdw;

// Бонус сета работает постоянно, пока надеты все три предмета Pale Echo.
// Активация Фазы Эха и её перезарядка на эти 7% не влияют.
public sealed class SpiritSetPlayer : ModPlayer
{
    // Менять процент нужно только здесь. Подсказка читает то же значение.
    public const int DamageBonusPercent = 7;

    // Флаг принадлежит конкретному игроку. Он нужен также для округления урона оружия.
    public bool FullSet { get; private set; }

    // Перед расчётом экипировки каждого тика убираем прошлое состояние.
    // Сам модификатор урона сбрасывает tModLoader при пересчёте характеристик.
    public override void ResetEffects() => FullSet = false;

    // Во время смерти обычный ResetEffects может не вызываться.
    public override void UpdateDead() => FullSet = false;

    private bool WearingPaleEcho()
    {
        // Первые три слота являются боевыми. Декоративная броня не даёт бонус.
        ModItem head = Player.armor[0].ModItem;
        ModItem body = Player.armor[1].ModItem;
        ModItem legs = Player.armor[2].ModItem;

        // Сравниваем внутренние имена. Язык игры на результат не влияет.
        if (head?.Name != "EchoHood" || body?.Name != "EchoMantle" || legs?.Name != "EchoGreaves")
            return false;

        // Поддерживаем встроенную броню и прежний мод PaleEcho. Все три вещи
        // должны принадлежать одной сборке, как и для исходного бонуса защиты.
        return head.Mod == body.Mod && head.Mod == legs.Mod
            && (head.Mod == Mod || head.Mod.Name == "PaleEcho");
    }

    public override void PostUpdateEquips()
    {
        // Обновление выполняется один раз после расчёта всей надетой брони.
        FullSet = WearingPaleEcho();
        if (!FullSet) return;

        // Аддитивные +7% к Spirit. Бонус складывается с усилениями урона игрока.
        // Менять Generic здесь нельзя, иначе бонус будет действовать и на другие классы.
        Player.GetDamage(Spirit.Instance) += DamageBonusPercent / 100f;

        // В инвентаре дописываем строку рядом с +1 к защите и описанием Фазы Эха.
        // На сервере требуется только расчёт урона, поэтому текст там не собираем.
        if (Main.dedServ || Player.whoAmI != Main.myPlayer || !Main.playerInventory) return;
        string line = Language.GetTextValue($"Mods.{Mod.Name}.SpiritSet.Bonus", DamageBonusPercent);
        Player.setBonus = string.IsNullOrEmpty(Player.setBonus) ? line : Player.setBonus + "\n" + line;
    }
}

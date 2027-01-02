using System;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.ModLoader;
using gegwdwdw.Content.Items.Armor;

namespace gegwdwdw;

// Три ID предметов однозначно задают комплект. Декоративные слоты в расчёт не входят.

public readonly record struct PhaseArmor(int Head, int Body, int Legs)
{
    // Слоты 0, 1, 2 соответствуют голове, корпусу и ногам.
    public static PhaseArmor WornBy(Player p) => new(p.armor[0].type, p.armor[1].type, p.armor[2].type);
    public bool Complete => Head > 0 && Body > 0 && Legs > 0;
}

// Здесь меняются параметры фазы и правила определения длительности.
public sealed class PhaseRules : ModSystem
{
    // 70% прозрачности оставляют 30% исходной видимости. Допустимый диапазон от 0 до 100.
    public const int TransparencyPercent = 70;
    public const float Opacity = (100 - TransparencyPercent) / 100f;

    // Бонус к шансу, в процентных пунктах. Урон критического удара не меняется.
    public const int CritBonusPoints = 50;

    // +100% означает двухкратную скорость. Одно значение управляет обеими осями.
    public const int SpeedBonusPercent = 100;
    public const float SpeedMultiplier = 1f + SpeedBonusPercent / 100f;
    public const float BaseVerticalSpeed = 4f; // Пикселей за игровой тик до бонуса.

    // Одна глобальная настройка отката для всех комплектов. Таймер свой у каждого игрока.
    public static int GlobalCooldownTicks = 20 * 60;
    // Эту кнопку игрок может переназначить в настройках управления.
    public static ModKeybind ActivateKey { get; private set; }

    // V — исходное назначение при первой загрузке.
    public override void Load() =>
        ActivateKey = KeybindLoader.RegisterKeybind(Mod, "EchoPhase", Keys.V);

    // Очищаем статические поля для перезагрузки мода.
    public override void Unload()
    {
        ActivateKey = null;
        GlobalCooldownTicks = 20 * 60;
    }

    // Проверяем только боевые слоты. У ванильной вещи нет ModItem, а у вещи
    // другого мода свой владелец, даже если внутренние имена совпадают.
    internal static bool IsModSet(Player p)
    {
        Item head = p.armor[0], body = p.armor[1], legs = p.armor[2];
        if (head.IsAir || body.IsAir || legs.IsAir) return false;
        Mod owner = ModContent.GetInstance<PhaseRules>().Mod;
        if (head.ModItem?.Mod != owner || body.ModItem?.Mod != owner || legs.ModItem?.Mod != owner)
            return false;

        // Состав задаёт сама броня через IsArmorSet. Например, капюшон Эха
        // требует накидку и поножи Эха. Текст подсказки на результат не влияет.
        return head.ModItem.IsArmorSet(head, body, legs)
            || body.ModItem.IsArmorSet(head, body, legs)
            || legs.ModItem.IsArmorSet(head, body, legs);
    }

    // Одна игровая секунда равна 60 тикам. Защищаем таймер от некорректного значения.
    private static int ToTicks(float seconds) =>
        float.IsFinite(seconds) ? (int)MathF.Round(Math.Clamp(seconds, .25f, 30f) * 60f) : 120;

    // Сначала проверяем право на режим. Старые записи ArmorTimes могут
    // менять длительность подходящего сета, но не открывают режим чужой броне.
    public static int DurationTicks(Player p)
    {
        if (!IsModSet(p)) return 0;
        PhaseArmor set = PhaseArmor.WornBy(p);
        var config = ModContent.GetInstance<PhaseConfig>();
        // Приоритет длительности — точное правило, затем параметры комплекта, затем автоматический расчёт.
        if (config.ArmorTimes != null)
            foreach (var r in config.ArmorTimes)
                if (r?.Head?.Type == set.Head && r.Body?.Type == set.Body && r.Legs?.Type == set.Legs)
                    return ToTicks(r.Seconds);

        // У Эха своя настройка. Для Шёпота сохраняем переключатель других комплектов.
        if (p.armor[0].ModItem is EchoHood && p.armor[1].ModItem is EchoMantle
            && p.armor[2].ModItem is EchoGreaves) return ToTicks(config.PaleEchoSeconds);
        if (!config.OtherSets) return 0;
        if (WhisperHelmet.WornBy(p)) return WhisperHelmet.SpiritSeconds * 60;

        // Автобаланс по защите только трёх вещей. Аксессуары и баффы время не меняют.
        int defense = p.armor[0].defense + p.armor[1].defense + p.armor[2].defense;
        return 90 + 3 * Math.Clamp(defense, 0, 70);
    }
}

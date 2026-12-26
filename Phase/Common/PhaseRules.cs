using System;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.ModLoader;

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

    // Распознаём один и тот же комплект в отдельном моде брони и во встроенном варианте.
    private static bool PaleEcho(Player p)
    {
        ModItem h = p.armor[0].ModItem, b = p.armor[1].ModItem, l = p.armor[2].ModItem;
        return h?.Name == "EchoHood" && b?.Name == "EchoMantle" && l?.Name == "EchoGreaves"
            && h.Mod == b.Mod && h.Mod == l.Mod && (h.Mod.Name == "PaleEcho" || h.Mod.Name == "gegwdwdw");
    }

    // Одна игровая секунда равна 60 тикам. Защищаем таймер от некорректного значения.
    private static int ToTicks(float seconds) =>
        float.IsFinite(seconds) ? (int)MathF.Round(Math.Clamp(seconds, .25f, 30f) * 60f) : 120;

    // Вызывать после UpdateArmorSets. В этот момент setBonus относится к надетым вещам.
    public static int DurationTicks(Player p)
    {
        PhaseArmor set = PhaseArmor.WornBy(p);
        if (!set.Complete || p.armor[0].IsAir || p.armor[1].IsAir || p.armor[2].IsAir) return 0;
        var config = ModContent.GetInstance<PhaseConfig>();
        // Приоритет длительности — точное правило, затем Pale Echo, затем автоматический расчёт.
        if (config.ArmorTimes != null)
            foreach (var r in config.ArmorTimes)
                if (r?.Head?.Type == set.Head && r.Body?.Type == set.Body && r.Legs?.Type == set.Legs)
                    return ToTicks(r.Seconds);

        if (PaleEcho(p)) return ToTicks(config.PaleEchoSeconds);
        if (!config.OtherSets || string.IsNullOrWhiteSpace(p.setBonus)) return 0;

        // Автобаланс по защите только трёх вещей. Аксессуары и баффы время не меняют.
        int defense = p.armor[0].defense + p.armor[1].defense + p.armor[2].defense;
        return 90 + 3 * Math.Clamp(defense, 0, 70);
    }
}

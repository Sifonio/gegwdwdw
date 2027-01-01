using System;
using System.Collections.Generic;
using System.ComponentModel;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader.Config;

namespace gegwdwdw;

// Поля появятся на странице настроек мода. Диапазон задаёт Range, шаг ползунка — Increment.

public sealed class PhaseConfig : ModConfig
{
    // Сервер задаёт одинаковые правила для всех игроков.
    public override ConfigScope Mode => ConfigScope.ServerSide;

    // Перезарядка в секундах после окончания действия.
    [DefaultValue(20), Range(1, 180)]
    public int CooldownSeconds = 20;

    // Сколько длится фаза для полного комплекта Pale Echo.
    [DefaultValue(2f), Range(.25f, 30f), Increment(.25f)]
    public float PaleEchoSeconds = 2f;

    // Автоматический расчёт только для других полных комплектов этого мода.
    [DefaultValue(true)]
    public bool OtherSets = true;

    // Меняет только длительность. Принадлежность комплекта проверяет PhaseRules.
    public List<PhaseSetRule> ArmorTimes = new();

    // При сохранении настроек переводим секунды отката в тики для следующих активаций.
    public override void OnChanged()
    {
        PhaseRules.GlobalCooldownTicks = Math.Clamp(CooldownSeconds, 1, 180) * 60;
    }

    // В сетевой игре только хост может принять новые параметры.
    public override bool AcceptClientChanges(ModConfig pendingConfig, int whoAmI, ref NetworkText message)
    {
        if (NetMessage.DoesPlayerSlotCountAsAHost(whoAmI)) return true;
        message = NetworkText.FromKey($"Mods.{Mod.Name}.Phase.HostOnly");
        return false;
    }
}

// Первая совпавшая тройка в списке имеет приоритет над автоматической длительностью.
public sealed class PhaseSetRule
{
    // В интерфейсе игрок выбирает три конкретных предмета.
    public ItemDefinition Head = new();
    public ItemDefinition Body = new();
    public ItemDefinition Legs = new();

    // Длительность для этой тройки. Минимальный шаг равен четверти секунды.
    [DefaultValue(3f), Range(.25f, 30f), Increment(.25f)]
    public float Seconds = 3f;

    // Заголовок свёрнутого правила в меню.
    public override string ToString() =>
        Language.GetTextValue("Mods.gegwdwdw.Phase.SetRuleSummary", Head?.DisplayName, Body?.DisplayName, Legs?.DisplayName, Seconds);
}

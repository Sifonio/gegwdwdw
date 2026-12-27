using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace gegwdwdw;

public sealed class SpiritModeTooltip : GlobalItem
{
    public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
    {
        if (item.headSlot < 0 && item.bodySlot < 0 && item.legSlot < 0) return;

        int index = tooltips.FindIndex(t => t.Mod == "Terraria" && t.Name == "SetBonus");
        if (index < 0) return;

        TooltipLine bonus = tooltips[index];
        Player player = Main.LocalPlayer;
        // Подсветка режима относится только к предметам нашего мода.
        if (item.ModItem?.Mod == Mod && player.GetModPlayer<PhasePlayer>().EquippedDuration > 0)
            bonus.OverrideColor = Color.Yellow;

        // Если перевод капюшона отсутствует, игра выводит его ключ как текст.
        // Сохраняем стандартный заголовок Terraria и существующие переводы.
        bool ru = Language.ActiveCulture.Name == "ru-RU";
        string missing = $"Mods.{Mod.Name}.Items.EchoHood.SetBonus";
        if (bonus.Text.Contains(missing))
            bonus.Text = bonus.Text.Replace(missing, ru ? "+1 к защите" : "+1 defense");

        // Процент и перевод те же, что в SpiritSetPlayer. Урон здесь не меняем.
        if (!player.GetModPlayer<SpiritSetPlayer>().FullSet) return;
        string damage = Language.GetTextValue($"Mods.{Mod.Name}.SpiritSet.Bonus",
            SpiritSetPlayer.DamageBonusPercent);
        var lines = new List<string>(bonus.Text.Replace("\r\n", "\n").Split('\n'));
        if (lines.RemoveAll(s => string.Equals(s.Trim(), damage, StringComparison.Ordinal)) == 0)
            return;

        // У Terraria один цвет на всю TooltipLine. Выносим постоянный бонус
        // в отдельную белую строку после жёлтого описания режима.
        bonus.Text = string.Join("\n", lines);
        tooltips.Insert(index + 1, new TooltipLine(Mod, "SpiritDamageBonus", damage)
        {
            OverrideColor = Color.White
        });
    }
}

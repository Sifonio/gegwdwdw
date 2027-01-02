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
        if (item.ModItem?.Mod != Mod) return;
        if (item.headSlot < 0 && item.bodySlot < 0 && item.legSlot < 0) return;

        int index = tooltips.FindIndex(t => t.Mod == "Terraria" && t.Name == "SetBonus");
        if (index < 0) return;

        TooltipLine bonus = tooltips[index];
        string missing = $"Mods.{Mod.Name}.Items.EchoHood.SetBonus";
        if (bonus.Text.Contains(missing))
            bonus.Text = bonus.Text.Replace(missing,
                Language.ActiveCulture.Name == "ru-RU" ? "+1 к защите" : "+1 defense");

        var phase = Main.LocalPlayer.GetModPlayer<PhasePlayer>();
        if (phase.EquippedDuration <= 0 ||
            !SetBonusText.Split(bonus.Text, phase.SpiritBonusText, out var mode, out var stats))
        {
            bonus.OverrideColor = Color.White;
            return;
        }

        bonus.Text = mode;
        bonus.OverrideColor = Color.Yellow;
        if (stats.Length > 0)
            tooltips.Insert(index + 1, new TooltipLine(Mod, "AdditionalSetBonuses", stats)
            {
                OverrideColor = Color.White
            });
    }
}

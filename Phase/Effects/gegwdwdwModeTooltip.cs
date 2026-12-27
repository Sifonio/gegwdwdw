using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace gegwdwdw;

// Terraria собирает описание комплекта в одну строку SetBonus с переносами.
// Перекрашиваем её после добавления всех эффектов, сохраняя оформление остальных строк.
public sealed class gegwdwdweTooltip : GlobalItem
{
    public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
    {
        // Не перекрашиваем бонус ванильной брони или предметов других модов.
        if (item.ModItem?.Mod != Mod) return;
        if (item.headSlot < 0 && item.bodySlot < 0 && item.legSlot < 0) return;
        if (Main.LocalPlayer.GetModPlayer<PhasePlayer>().EquippedDuration <= 0) return;

        foreach (var line in tooltips)
        {
            if (line.Mod == "Terraria" && line.Name == "SetBonus")
                line.OverrideColor = Color.Yellow;
        }
    }
}

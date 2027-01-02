using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using gegwdwdw.Content.Items.Armor;

namespace gegwdwdw.Content.Buffs;

public sealed class WhisperFury : ModBuff
{
    public override void SetStaticDefaults() => Main.buffNoSave[Type] = true;
    public override bool RightClick(int buffIndex) => false;

    public override void ModifyBuffText(ref string buffName, ref string tip, ref int rare)
    {
        int percent = Main.LocalPlayer.GetModPlayer<WhisperSetPlayer>().Percent;
        tip = Language.GetTextValue($"Mods.{Mod.Name}.Buffs.WhisperFury.Description", percent);
    }
}

public sealed class WhisperFuryCooldown : ModBuff
{
    public override void SetStaticDefaults() => Main.buffNoSave[Type] = true;
    public override bool RightClick(int buffIndex) => false;
}

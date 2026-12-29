using System;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using static gegwdwdw.RelicBalance;

namespace gegwdwdw;

// Значки служат только для отображения в стандартной полосе Terraria.
// Выдача значка командой не меняет ни урон, ни продолжительность неуязвимости.
public sealed class SpectralWard : ModBuff
{
    public override string Texture => RelicArt.Root + "Buffs/SpectralWard";

    public override void SetStaticDefaults()
    {
        Main.buffNoSave[Type] = true;
        // У оболочки нет срока действия. Она держится до попадания или смены колокола.
        Main.buffNoTimeDisplay[Type] = true;
    }

    // Удалять один лишь индикатор правой кнопкой было бы обманчиво.
    public override bool RightClick(int buffIndex) => false;

    public override void ModifyBuffText(ref string buffName, ref string tip, ref int rare)
    {
        if (Main.gameMenu || Main.dedServ) return;
        // Источник процента тот же, что в ModifyHurt. При смене языка Terraria
        // подставит новую строку. До загрузки экипировки оставляем общее описание.
        int percent = Main.LocalPlayer.GetModPlayer<RelicPlayer>().WardPercent;
        if (percent > 0)
            tip = Language.GetTextValue("Mods.gegwdwdw.RelicInfo.WardProtection", percent);
    }
}

public sealed class SpiritInvulnerability : ModBuff
{
    public override string Texture => RelicArt.Root + "Buffs/SpiritInvulnerability";
    // Время под иконкой берётся из PhaseClock.ActiveLeft. Откат сюда не входит.
    public override void SetStaticDefaults() => Main.buffNoSave[Type] = true;
    public override bool RightClick(int buffIndex) => false;
}

// Одна иконка для двух ступеней. Сам значок не меняет скорость, поэтому
// отсутствие места на панели не мешает ускорению и выдача баффа его не активирует.
public sealed class SpectralRush : ModBuff
{
    public override string Texture => RelicArt.Root + "Buffs/SpectralRush";

    public override void SetStaticDefaults()
    {
        Main.buffNoSave[Type] = true;
        // Оставшееся время уже показывает соседний значок Режима Духа.
        Main.buffNoTimeDisplay[Type] = true;
    }

    public override bool RightClick(int buffIndex) => false;

    // При смене подвески на щит во время фазы текст обновится в том же слоте.
    public override void ModifyBuffText(ref string buffName, ref string tip, ref int rare)
    {
        if (Main.gameMenu || Main.dedServ || (uint)Main.myPlayer >= Main.maxPlayers) return;
        int percent = Main.LocalPlayer.GetModPlayer<RelicPlayer>().SpiritSpeedPercent;
        if (percent > 0)
            tip = Language.GetTextValue("Mods.gegwdwdw.RelicInfo.RushSpeed", percent);
    }
}

public sealed partial class RelicPlayer
{
    internal int WardPercent => (int)MathF.Round(100f * WardReduction(last.Bell));

    // Два тика оставляют один тик после штатного уменьшения buffTime.
    // Пока щит готов, обновляем тот же слот, без нового баффа на каждом кадре.
    private void SyncWardIcon() => SetIcon<SpectralWard>(State.WardReady ? 2 : 0);

    private void SyncStatusIcons()
    {
        SyncWardIcon();
        SetIcon<SpiritInvulnerability>(Clock.ActiveLeft);
        // Ноль сразу снимает ускорение с панели при выходе или снятии реликвии.
        SetIcon<SpectralRush>(SpiritSpeedPercent > 0 ? Clock.ActiveLeft : 0);
    }

    // При входе в мир и смерти сбрасываем только наши значки, без звука разбития.
    private void ClearStatusIcons()
    {
        SetIcon<SpectralWard>(0);
        SetIcon<SpiritInvulnerability>(0);
        SetIcon<SpectralRush>(0);
    }

    // В сети источником остаются собственные часы и заряды игрока.
    // Для стандартной панели достаточно локального значка, без отдельного пакета.
    private void SetIcon<T>(int ticks) where T : ModBuff
    {
        if (!Owner || Main.dedServ) return;
        int type = ModContent.BuffType<T>();
        int slot = Player.FindBuffIndex(type);
        if (ticks <= 0 || Player.dead || Player.ghost)
        {
            if (slot >= 0) Player.DelBuff(slot);
            return;
        }

        if (slot < 0)
        {
            // Не вытесняем выпитое зелье, если все места заняты.
            // При освобождении места следующий тик сам вернёт значок.
            if (Array.IndexOf(Player.buffType, 0) < 0) return;
            Player.AddBuff(type, ticks, quiet: true);
            slot = Player.FindBuffIndex(type);
        }
        // Если иммунитет не дал добавить значок, слота не будет. Сверяем время
        // с игрой, в том числе при досрочном снятии брони и поправках от сервера.
        if (slot >= 0) Player.buffTime[slot] = ticks;
    }
}

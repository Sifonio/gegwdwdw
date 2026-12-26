using Terraria;
using Terraria.ModLoader;

namespace gegwdwdw.Common;

// Выбор следующего удара происходит у владельца в Shoot. Номер уходит в ai[0].
public sealed class ComboPlayer : ModPlayer
{
    private int lastItem;
    private int next;
    private ulong until;

    public int Begin(int itemType, int duration)
    {
        if (itemType != lastItem || Main.GameUpdateCount > until)
            next = 0;
        int result = next;
        next = (next + 1) % 3;
        lastItem = itemType;
        until = Main.GameUpdateCount + (ulong)duration + 42UL;
        return result;
    }

    public override void PostUpdate()
    {
        if (Player.HeldItem.type != lastItem)
            lastItem = 0;
    }

    public override void UpdateDead() => lastItem = 0;
}
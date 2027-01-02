using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using gegwdwdw.MarshSpirits;

namespace gegwdwdw;

// Из болотных материалов остаётся только мох. Внутреннее имя и путь
// совпадают с прежними, поэтому уже собранные стопки сохраняются.
public sealed class MossTuft : ModItem
{
    public override string Texture => $"{Mod.Name}/Relics/Materials/{Name}";
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 25;

    public override void SetDefaults()
    {
        Item.width = Item.height = 24;
        Item.maxStack = Item.CommonMaxStack;
        Item.value = Item.sellPrice(silver: 1);
        Item.rare = ItemRarityID.Blue;
    }
}

internal static class MarshLoot
{
    // Вызывается из SpiritMob.ModifyNPCLoot. Остальным духам не добавляем
    // материалов в таблицу дропа и бестиарий. С Моховика по-прежнему падает 1–3 шт.
    internal static void Register(SpiritMob mob, NPCLoot loot)
    {
        if (mob is Mossling)
            loot.Add(ItemDropRule.Common(ModContent.ItemType<MossTuft>(), 1, 1, 3));
    }
}

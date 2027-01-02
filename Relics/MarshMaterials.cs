using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.Tile_Entities;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.Default;
using gegwdwdw.MarshSpirits;

namespace gegwdwdw;

// Каждому материалу соответствует своя прозрачная пиктограмма 32×32 в Relics/Materials.
public abstract class MarshMaterial : ModItem
{
    // Путь внутри архива мода без расширения PNG. Имя должно совпадать с ресурсом.
    public override string Texture => $"{Mod.Name}/Relics/Materials/{Name}";
    // В режиме путешествия один материал требует 25 экземпляров для исследования.
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 25;

    // Ранние материалы доступны до Стены плоти. Цвет подсказывает этап прогрессии.
    public override void SetDefaults()
    {
        Item.width = Item.height = 24;
        Item.maxStack = Item.CommonMaxStack;
        Item.value = Item.sellPrice(silver: 1);
        Item.rare = ItemRarityID.Blue;
    }
}

// Клочок мха с дневного Моховика.
public sealed class MossTuft : MarshMaterial { }

internal static class MarshLoot
{
    internal static void Register(SpiritMob mob, NPCLoot loot)
    {
        if (mob is not Mossling) return;
        loot.Add(ItemDropRule.Common(ModContent.ItemType<MossTuft>(), 1, 1, 3));
        loot.Add(ItemDropRule.NotScalingWithLuck(ModContent.ItemType<BarkSplinter>(), 20));
    }
}

// В старых сохранениях tModLoader загружает отсутствующий предмет как UnloadedItem.
// Сопоставляем и мод, и старое имя, чтобы сохранить всё остальное, в том числе чужие заглушки.
public sealed class RetiredMarshMaterials : ModSystem
{
    private static void ClearSlot(Item item)
    {
        if (item?.ModItem is UnloadedItem
            {
                ModName: "gegwdwdw",
                ItemName: "RustyRing" or "MirrorTag" or "GlassTear" or "EchoDroplet"
            })
            item.TurnToAir();
    }

    private static void ClearSlots(Item[] items)
    {
        if (items == null) return;
        foreach (Item item in items) ClearSlot(item);
    }

    internal static void ClearPlayer(Player player)
    {
        ClearSlots(player.inventory);
        ClearSlots(player.bank?.item);
        ClearSlots(player.bank2?.item);
        ClearSlots(player.bank3?.item);
        ClearSlots(player.bank4?.item);
        ClearSlot(player.trashItem);
    }

    public override void PostWorldLoad()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        foreach (Chest chest in Main.chest)
            if (chest != null) ClearSlots(chest.item);

        foreach (TileEntity entity in TileEntity.ByID.Values)
            if (entity is TEItemFrame frame) ClearSlot(frame.item);
    }
}

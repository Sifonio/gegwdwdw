using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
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
        Item.rare = this is GlassTear ? ItemRarityID.Pink : ItemRarityID.Blue;
    }
}

// Отдельные классы обеспечивают постоянные ID для сохранений, локализации и рецептов.
// Клочок мха с дневного Моховика.
public sealed class MossTuft : MarshMaterial { }
// Стеклянная слеза со Стеклокрыла.
public sealed class GlassTear : MarshMaterial { }

// Вызывается из SpiritMob.ModifyNPCLoot. Движок сам создаёт добычу на сервере и показывает её в бестиарии.
internal static class MarshLoot
{
    // По типу побеждённого духа выбираем материал и диапазон количества в одной стопке.
    internal static void Register(SpiritMob mob, NPCLoot loot)
    {
        // Для остальных духов правило не добавляем. Их собственная добыча не меняется.
        var (item, min, max) = mob switch
        {
            Mossling => (ModContent.ItemType<MossTuft>(), 1, 3),
            Glasswing => (ModContent.ItemType<GlassTear>(), 2, 4),
            _ => (0, 0, 0)
        };
        // Знаменатель 1 гарантирует выпадение от min до max экземпляров.
        if (item != 0) loot.Add(ItemDropRule.Common(item, 1, min, max));
    }
}

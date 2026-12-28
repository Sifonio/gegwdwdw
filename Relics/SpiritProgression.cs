using Terraria;
using Terraria.Localization;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.GameContent.ItemDropRules;
using gegwdwdw.MarshSpirits;

namespace gegwdwdw;

// Регистрируем правила один раз при загрузке. Зону проверяем в момент смерти,
// иначе игра запомнила бы лишь состояние мира при запуске сервера.
internal sealed class NightFind : IItemDropRuleCondition
{
    // Условие получения Обрывка тени проверяется для получателя добычи.
    public bool CanDrop(DropAttemptInfo info) => info.npc != null && !info.npc.SpawnedFromStatue
        && !info.npc.friendly && info.player?.ZoneGraveyard == true;

    // В бестиарии условие остаётся видимым даже вне события или биома.
    public bool CanShowItemDropInUI() => true;
    // Ключ Graves находится в Relics/Localization в обеих локализациях.
    public string GetConditionDescription() =>
        Language.GetTextValue("Mods.gegwdwdw.NightFind.Graves");
}

// В этой версии нет AddRecipes для аксессуаров. Старшие реликвии остаются в сохранениях.
// Находки добавляются в бестиарий через обычные правила. Каждый бросок независим.
public sealed class SpiritFinds : GlobalNPC
{
    // Здесь меняются источники и шансы всех пяти находок. Последнее число в правиле задаёт знаменатель.
    public override void ModifyNPCLoot(NPC npc, NPCLoot loot)
    {
        // Осколок коры. Один шанс из 4.
        if (npc.type == ModContent.NPCType<Mossling>()) loot.Add(ItemDropRule.Common(ModContent.ItemType<BarkSplinter>(), 4));
        // Стеклянный зрачок. Один шанс из 5.
        if (npc.type == NPCID.DemonEye) loot.Add(ItemDropRule.Common(ModContent.ItemType<GlassPupil>(), 5));
        // Потерянная страница. Один шанс из 5.
        if (npc.type == NPCID.Zombie) loot.Add(ItemDropRule.Common(ModContent.ItemType<LostPage>(), 5));
        // У призрака, пары молодожёнов, зомби и глаза обрывок выпадает только на кладбище.
        if (npc.type is NPCID.Ghost or NPCID.TheGroom or NPCID.TheBride or NPCID.Zombie or NPCID.DemonEye
            || NPCID.Sets.Zombies[npc.type])
            loot.Add(ItemDropRule.ByCondition(new NightFind(), ModContent.ItemType<ShadowScrap>(), 3));
        // Ржавый язычок. Один шанс из 4.
        if (npc.type == ModContent.NPCType<Ringer>()) loot.Add(ItemDropRule.Common(ModContent.ItemType<RustClapper>(), 4));
    }
}

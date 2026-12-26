using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using gegwdwdw.Common;

namespace gegwdwdw.Content.Items.Armor;

[AutoloadEquip(EquipType.Head)]
public sealed class EchoHood : EchoArmorItem
{
    private const int BonusDefense = 1;

    public override void SetStaticDefaults()
    {
        // Лицо и глаза уже нарисованы на капюшоне.
        ArmorIDs.Head.Sets.DrawHead[Item.headSlot] = false;
        ArmorIDs.Head.Sets.PreventBeardDraw[Item.headSlot] = true;
    }

    public override void SetDefaults()
    {
        Item.width = 22;
        Item.height = 20;
        Item.defense = 1;
        Item.rare = ItemRarityID.White;
        Item.value = Item.sellPrice(copper: 20);
    }

    public override void AddRecipes()
    {
        RegisterArmorRecipe(wood: 5);
    }

    // Бонус обрабатывает только капюшон, поэтому защита начисляется один раз.
    public override bool IsArmorSet(Item head, Item body, Item legs)
    {
        return head.type == Type
            && body.type == ModContent.ItemType<EchoMantle>()
            && legs.type == ModContent.ItemType<EchoGreaves>();
    }

    public override void UpdateArmorSet(Player player)
    {
        player.statDefense += BonusDefense;
        player.setBonus = Language.GetTextValue(
            $"Mods.{Mod.Name}.Items.EchoHood.SetBonus", BonusDefense);
    }
}
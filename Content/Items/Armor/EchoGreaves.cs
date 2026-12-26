using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using gegwdwdw.Common;

namespace gegwdwdw.Content.Items.Armor;

[AutoloadEquip(EquipType.Legs)]
public sealed class EchoGreaves : EchoArmorItem
{
    public override void SetStaticDefaults()
    {
        ArmorIDs.Legs.Sets.HidesBottomSkin[Item.legSlot] = true;
    }

    public override void SetDefaults()
    {
        Item.width = 22;
        Item.height = 18;
        Item.defense = 1;
        Item.rare = ItemRarityID.White;
        Item.value = Item.sellPrice(copper: 20);
    }

    public override void AddRecipes()
    {
        RegisterArmorRecipe(wood: 5);
    }
}
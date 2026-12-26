using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using gegwdwdw.Common;

namespace gegwdwdw.Content.Items.Armor;

[AutoloadEquip(EquipType.Body)]
public sealed class EchoMantle : EchoArmorItem
{
    public override void SetStaticDefaults()
    {
        // Рукава и перчатки входят в текстуру накидки.
        ArmorIDs.Body.Sets.HidesTopSkin[Item.bodySlot] = true;
    }

    public override void SetDefaults()
    {
        Item.width = 30;
        Item.height = 20;
        Item.defense = 2;
        Item.rare = ItemRarityID.White;
        Item.value = Item.sellPrice(copper: 40);
    }

    public override void AddRecipes()
    {
        RegisterArmorRecipe(wood: 10);
    }
}
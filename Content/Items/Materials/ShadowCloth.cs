using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Content.Items.Materials;

public sealed class ShadowCloth : ModItem
{
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 25;

    public override void SetDefaults()
    {
        Item.width = 32;
        Item.height = 28;
        Item.maxStack = Item.CommonMaxStack;
        Item.material = true;
        Item.rare = ItemRarityID.Blue;
        Item.value = Item.sellPrice(silver: 1);
    }
}

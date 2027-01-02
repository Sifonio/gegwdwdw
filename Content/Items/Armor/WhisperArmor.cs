using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using gegwdwdw.Content.Items.Materials;

namespace gegwdwdw.Content.Items.Armor;

public abstract class WhisperArmor : ModItem
{
    protected void SetArmor(int width, int height, int defense, int silver)
    {
        Item.width = width;
        Item.height = height;
        Item.defense = defense;
        Item.rare = ItemRarityID.Green;
        Item.value = Item.sellPrice(silver: silver);
    }

    protected void RegisterRecipes(int scalesOrSamples, int shards, int cloth)
    {
        // Отдельный рецепт для каждого зла мира.
        foreach (int material in new[] { ItemID.ShadowScale, ItemID.TissueSample })
        {
            CreateRecipe()
                .AddIngredient(material, scalesOrSamples)
                .AddIngredient<ShadowShard>(shards)
                .AddIngredient<ShadowCloth>(cloth)
                .AddTile(TileID.Anvils)
                .Register();
        }
    }
}

[AutoloadEquip(EquipType.Head)]
public sealed class WhisperHelmet : WhisperArmor
{
    internal const int SpiritSeconds = 2;
    internal const int FrameCount = 20;
    internal const int FrameTicks = 4;
    private const string LiningName = "WhisperHelmetLining";

    public override void Load()
    {
        EquipLoader.AddEquipTexture(Mod, Texture + "_Back", EquipType.Head, name: LiningName);
    }

    public override void SetStaticDefaults()
    {
        // Подкладка идёт за головой, а подвижные складки остаются поверх лица.
        ArmorIDs.Head.Sets.FrontToBackID[Item.headSlot] =
            EquipLoader.GetEquipSlot(Mod, LiningName, EquipType.Head);

        // Лицо, глаза и бороду рисует игра в открытой части капюшона.
        ArmorIDs.Head.Sets.DrawHead[Item.headSlot] = true;
        ArmorIDs.Head.Sets.DrawFullHair[Item.headSlot] = false;
        ArmorIDs.Head.Sets.DrawHatHair[Item.headSlot] = false;
        ArmorIDs.Head.Sets.DrawsBackHairWithoutHeadgear[Item.headSlot] = false;
        Main.RegisterItemAnimation(Type, new DrawAnimationVertical(FrameTicks, FrameCount));
    }

    public override void SetDefaults() => SetArmor(44, 34, defense: 5, silver: 50);

    public override void UpdateEquip(Player player) => player.GetDamage(Spirit.Instance) += 0.04f;

    public override void AddRecipes() => RegisterRecipes(scalesOrSamples: 5, shards: 1, cloth: 3);

    private static bool Complete(Item head, Item body, Item legs) =>
        head.ModItem is WhisperHelmet && body.ModItem is WhisperBreastplate && legs.ModItem is WhisperBoots;

    internal static bool WornBy(Player player) =>
        Complete(player.armor[0], player.armor[1], player.armor[2]);

    public override bool IsArmorSet(Item head, Item body, Item legs) => Complete(head, body, legs);

    public override void UpdateArmorSet(Player player)
    {
        if (Main.dedServ || player.whoAmI != Main.myPlayer) return;
        player.setBonus = Language.GetTextValue($"Mods.{Mod.Name}.Items.WhisperHelmet.SetBonus",
            WhisperSetPlayer.DurationSeconds, WhisperSetPlayer.MaxPercent, WhisperSetPlayer.CooldownSeconds);
    }
}

[AutoloadEquip(EquipType.Body)]
public sealed class WhisperBreastplate : WhisperArmor
{
    public override void SetStaticDefaults() =>
        ArmorIDs.Body.Sets.HidesTopSkin[Item.bodySlot] = true;

    public override void SetDefaults() => SetArmor(42, 38, defense: 7, silver: 80);

    public override void UpdateEquip(Player player) => player.GetDamage(Spirit.Instance) += 0.07f;

    public override void AddRecipes() => RegisterRecipes(scalesOrSamples: 10, shards: 3, cloth: 7);
}

[AutoloadEquip(EquipType.Legs)]
public sealed class WhisperBoots : WhisperArmor
{
    public override void SetStaticDefaults() =>
        ArmorIDs.Legs.Sets.HidesBottomSkin[Item.legSlot] = true;

    public override void SetDefaults() => SetArmor(40, 30, defense: 5, silver: 50);

    public override void UpdateEquip(Player player) => player.moveSpeed += 0.06f;

    public override void AddRecipes() => RegisterRecipes(scalesOrSamples: 5, shards: 2, cloth: 5);
}

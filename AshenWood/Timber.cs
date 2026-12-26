using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.Core;

namespace gegwdwdw;

// Имена ModItem, которые уже могут быть в основном моде. Это не ванильное Ash Wood.
internal static class AshMaterial
{
    internal static readonly string[] Names = { "AshenWood", "AshenWoodItem", "AshenWoodBlock", "AshenWoodBlockItem" };

    // Проверяем классы до загрузки контента, чтобы не создавать второй предмет с тем же названием.
    internal static bool NeedTimber(Mod mod) => !AssemblyManager.GetLoadableTypes(mod.Code)
        .Any(t => !t.IsAbstract && typeof(ModItem).IsAssignableFrom(t) && Names.Contains(t.Name));

    internal static int Resolve(Mod mod)
    {
        foreach (string name in Names)
            if (mod.TryFind<ModItem>(name, out var item)) return item.Type;
        return mod.Find<ModItem>(nameof(AWTimber)).Type;
    }
}

// Резервный блок нужен только проектам, где ещё нет своей пепельной древесины.
public sealed class AWTimber : ModItem
{
    public override bool IsLoadingEnabled(Mod mod) => AshMaterial.NeedTimber(mod);
    public override string Texture => $"{Mod.Name}/AshenWood/Items/{Name}";
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 100;
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(ModContent.TileType<AWTimberTile>());
        Item.width = Item.height = 20;
    }
    public override void AddRecipes() => CreateRecipe(10)
        .AddIngredient(ItemID.Wood, 10).AddIngredient(ItemID.AshBlock)
        .AddTile(TileID.WorkBenches).Register();
}

public sealed class AWTimberTile : ModTile
{
    public override bool IsLoadingEnabled(Mod mod) => AshMaterial.NeedTimber(mod);
    public override string Texture => $"{Mod.Name}/AshenWood/Tiles/{Name}";
    public override void SetStaticDefaults()
    {
        Main.tileSolid[Type] = Main.tileBlockLight[Type] = true;
        DustType = DustID.WoodFurniture;
        AddMapEntry(new Color(96, 84, 76), ModContent.GetInstance<AWTimber>().DisplayName);
    }
}

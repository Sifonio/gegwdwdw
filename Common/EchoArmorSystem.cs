using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace gegwdwdw.Common;

public sealed class EchoArmorSystem : ModSystem
{
    internal int BarGroup { get; private set; }

    public override void AddRecipeGroups()
    {
        // Одна группа позволяет смешивать оба вида слитков в одном рецепте.
        var metals = new RecipeGroup(
            () => Language.GetTextValue($"Mods.{Mod.Name}.RecipeGroups.CopperOrTinBar"),
            ItemID.CopperBar, ItemID.TinBar);
        BarGroup = RecipeGroup.RegisterGroup($"{Mod.Name}:EchoCopperOrTinBar", metals);
    }
}

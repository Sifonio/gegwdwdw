using Terraria.ID;
using Terraria.ModLoader;

namespace gegwdwdw.Common;

// Общие правила для трёх предметов. Сам этот класс не создаёт предмет.
public abstract class EchoArmorItem : ModItem
{
    protected void RegisterArmorRecipe(int wood)
    {
        CreateRecipe()
            .AddRecipeGroup(RecipeGroupID.Wood, wood)
            .AddTile(TileID.WorkBenches)
            .Register();
    }
}

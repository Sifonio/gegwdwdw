using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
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

    private Texture2D IconGlow => ModContent.GetInstance<EchoArmorSystem>().GetIconGlow(Type);

    public override void PostDrawInInventory(SpriteBatch spriteBatch, Vector2 position,
        Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
    {
        // Сохраняем прозрачность, которую интерфейс задал иконке.
        float opacity = drawColor.A / 255f;
        spriteBatch.Draw(IconGlow, position, frame, Color.White * opacity,
            0f, origin, scale, SpriteEffects.None, 0f);
    }

    public override void PostDrawInWorld(SpriteBatch spriteBatch, Color lightColor,
        Color alphaColor, float rotation, float scale, int whoAmI)
    {
        // Предмет на земле выравнивается по нижней границе хитбокса.
        Main.GetItemDrawFrame(Item.type, out _, out Rectangle frame);
        Vector2 origin = new Vector2(frame.Width, frame.Height) * 0.5f;
        Vector2 position = Item.Bottom - Main.screenPosition - new Vector2(0f, origin.Y);
        spriteBatch.Draw(IconGlow, position, frame, Item.GetAlpha(Color.White),
            rotation, origin, scale, SpriteEffects.None, 0f);
    }
}
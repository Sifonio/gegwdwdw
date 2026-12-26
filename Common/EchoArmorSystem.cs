using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using gegwdwdw.Content.Items.Armor;

namespace gegwdwdw.Common;

public sealed class EchoArmorSystem : ModSystem
{
    internal int BarGroup { get; private set; }

    private readonly Dictionary<int, Asset<Texture2D>> iconGlows = new();
    private readonly Dictionary<Texture2D, Asset<Texture2D>> wornGlows = new();

    public override void AddRecipeGroups()
    {
        // Одна группа позволяет смешивать оба вида слитков в одном рецепте.
        var metals = new RecipeGroup(
            () => Language.GetTextValue($"Mods.{Mod.Name}.RecipeGroups.CopperOrTinBar"),
            ItemID.CopperBar, ItemID.TinBar);
        BarGroup = RecipeGroup.RegisterGroup($"{Mod.Name}:EchoCopperOrTinBar", metals);
    }

    public override void PostSetupContent()
    {
        if (Main.dedServ)
            return;

        RegisterMasks<EchoHood>("Head");
        RegisterMasks<EchoMantle>("Body");
        RegisterMasks<EchoGreaves>("Legs");
    }

    private void RegisterMasks<T>(string slot) where T : EchoArmorItem
    {
        T item = ModContent.GetInstance<T>();
        string texture = item.Texture;
        string folder = texture.Substring(0, texture.LastIndexOf('/'));
        string mask = $"{folder}/GlowMasks/{item.Name}";

        // Загружаем один раз, вне цикла отрисовки.
        Texture2D worn = LoadTexture($"{texture}_{slot}").Value;
        iconGlows.Add(item.Type, LoadTexture($"{mask}_Glow"));
        wornGlows.Add(worn, LoadTexture($"{mask}_{slot}_Glow"));
    }

    private static Asset<Texture2D> LoadTexture(string path)
    {
        return ModContent.Request<Texture2D>(path, AssetRequestMode.ImmediateLoad);
    }

    internal Texture2D GetIconGlow(int type) => iconGlows[type].Value;

    internal bool TryGetWornGlow(Texture2D texture, out Asset<Texture2D> glow)
    {
        return wornGlows.TryGetValue(texture, out glow);
    }

    public override void Unload()
    {
        iconGlows.Clear();
        wornGlows.Clear();
    }
}